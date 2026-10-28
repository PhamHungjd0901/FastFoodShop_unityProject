using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    public sealed class VietnameseVoice : MonoBehaviour
    {
        public ShopDay day;
        [Header("Microphone amplitude (RMS, not amperes)")]
        [Range(.25f,4)] public float inputGain=1;
        [Range(.005f,.3f)] public float mediumThreshold=.04f;
        [Range(.02f,.6f)] public float highThreshold=.12f;
        public float requiredHighSeconds=1.2f, minimumCallDuration=1.5f, syllableGap=.15f;
        public VoiceLoudness LastAudio {get;private set;}
        public VoiceLoudness CurrentAudio => clip&&liveMeter!=null?liveMeter.Result:LastAudio;
        public bool IsRecording => clip;
        public static string LevelName(VoiceLevel level)=>level==VoiceLevel.High?"CAO":level==VoiceLevel.Medium?"VỪA":"THƯỜNG";
        public string modelFolder="Vosk/vosk-model-small-vn-0.4";
        public bool useCommandGrammar=true;
        const string Grammar="[\"lan nướng thịt\",\"nướng thịt\",\"nướng thịt bò\",\"lan làm bánh\",\"làm bánh\",\"làm bánh burger\",\"giao bánh\",\"giao burger\",\"giao món\",\"mang bánh ra quầy\",\"lấy thịt\",\"lấy thịt bò\",\"lấy rau\",\"lấy bánh\",\"lấy sốt\",\"lan lấy rau\",\"phụ trách bếp\",\"lan phụ trách bếp\",\"nam phụ trách bếp\",\"hoa phụ trách bếp\",\"nhận order\",\"phụ trách order\",\"dọn dẹp\",\"lau bàn\",\"quét nhà\",\"lau nhà\",\"lau kính\",\"xếp kho\",\"phụ trách kho\",\"dừng lại\",\"tiếp tục\",\"làm tiếp\",\"đơn hàng\",\"chào\",\"cứu với\",\"cứu tôi\",\"công an ơi cứu với\",\"cảnh sát ơi cứu với\",\"mở quán\",\"đóng quán\",\"đừng nướng thịt\",\"không làm bánh\",\"[unk]\"]";
        public string Status {get;private set;}="Đang nạp Vosk tiếng Việt";
        public string LastText {get;private set;}="";
        public string LastIntent {get;private set;}="";
        public bool IsReady => model!=IntPtr.Zero;
        IntPtr model; Task<IntPtr> loading; Task<string> decoding; AudioClip clip; string device; bool disposed; float began;
        VoiceLevelAnalyzer liveMeter; int readFrame; VoiceLoudness pendingAudio;
        readonly object nativeLock=new object();
        [Serializable] class Transcript { public string text; }
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern void vosk_set_log_level(int level);
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vosk_model_new([MarshalAs(UnmanagedType.LPUTF8Str)]string path);
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern void vosk_model_free(IntPtr p);
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vosk_recognizer_new(IntPtr p,float rate);
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vosk_recognizer_new_grm(IntPtr p,float rate,[MarshalAs(UnmanagedType.LPUTF8Str)]string grammar);
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern int vosk_recognizer_accept_waveform(IntPtr p,byte[] data,int length);
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vosk_recognizer_final_result(IntPtr p);
        [DllImport("libvosk",CallingConvention=CallingConvention.Cdecl)] static extern void vosk_recognizer_free(IntPtr p);
        void Start()
        {
            string path=Path.Combine(Application.streamingAssetsPath,modelFolder);
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            loading=Task.Run(()=>{lock(nativeLock){if(disposed)return IntPtr.Zero;vosk_set_log_level(-1);var p=vosk_model_new(path);if(disposed&&p!=IntPtr.Zero){vosk_model_free(p);return IntPtr.Zero;}return p;}});
#else
            Status="Bản thử Vosk hiện cấu hình Windows x64";
#endif
        }
        void Update()
        {
            if(loading!=null&&loading.IsCompleted)
            {
                if(loading.IsFaulted)Status="Vosk chưa nạp được: "+loading.Exception.GetBaseException().Message;
                else{model=loading.Result;Status=IsReady?"Vosk offline sẵn sàng":"Thiếu mô hình Vosk";}loading=null;
            }
            if(decoding!=null&&decoding.IsCompleted)
            {
                if(decoding.IsFaulted)Status="Lỗi nhận diện: "+decoding.Exception.GetBaseException().Message;
                else{var result=JsonUtility.FromJson<Transcript>(decoding.Result);LastText=result?.text??"";LastAudio=pendingAudio;Status=string.IsNullOrWhiteSpace(LastText)?"Chưa nghe rõ, giữ V và nói lại":"Vosk offline sẵn sàng";if(!string.IsNullOrWhiteSpace(LastText))DispatchWithAudio(LastText,pendingAudio);}decoding=null;
            }
            var keys=Keyboard.current;
            if(clip&&StaffTaskUI.IsModal){Microphone.End(device);Destroy(clip);clip=null;Status="Đã dừng nghe khi mở bảng nhân viên";}
            if(clip){UpdateLiveMeter();if(keys==null||keys.vKey.wasReleasedThisFrame||Time.realtimeSinceStartup-began>=8||day.computer.IsVisible||day.sleeping)FinishRecording();}
            if(keys==null||!IsReady||day.computer.IsVisible||day.sleeping||StaffTaskUI.IsModal||keys.shiftKey.isPressed)return;
            if(keys.pageUpKey.wasPressedThisFrame)inputGain=Mathf.Min(4,inputGain+.25f);
            if(keys.pageDownKey.wasPressedThisFrame)inputGain=Mathf.Max(.25f,inputGain-.25f);
            if(keys.vKey.wasPressedThisFrame&&!keys.shiftKey.isPressed)BeginRecording();
        }
        void UpdateLiveMeter()
        {
            int end=Microphone.GetPosition(device),size=Mathf.Max(1,clip.frequency/20);
            var window=new float[size*clip.channels];
            while(readFrame+size<=end){clip.GetData(window,readFrame);liveMeter.Push(window,0,window.Length,(float)size/clip.frequency);readFrame+=size;}
        }
        public void BeginRecording()
        {
            if(!IsReady||decoding!=null||clip)return;
            if(Microphone.devices.Length==0){Status="Không tìm thấy microphone";return;}
            try{device=Microphone.devices[0];clip=Microphone.Start(device,false,10,16000);readFrame=0;liveMeter=new VoiceLevelAnalyzer(mediumThreshold,highThreshold,inputGain,syllableGap);began=Time.realtimeSinceStartup;Status="Đang nghe · Thả V khi nói xong";}
            catch(Exception e){Status="Microphone chưa dùng được: "+e.Message;}
        }
        public void FinishRecording()
        {
            if(!clip)return;int frames=Microphone.GetPosition(device);Microphone.End(device);
            if(frames<1600){Destroy(clip);clip=null;Status="Giữ V lâu hơn để nói";return;}
            float[] audio=new float[frames*clip.channels];clip.GetData(audio,0);int channels=clip.channels;int rate=clip.frequency;Destroy(clip);clip=null;
            pendingAudio=AnalyzeAudio(audio,rate,channels);LastAudio=pendingAudio;
            int samples=(int)((double)frames*16000/rate);var pcm=new byte[samples*2];
            for(int i=0;i<samples;i++){int at=Math.Min(frames-1,(int)((double)i*rate/16000));float value=0;for(int c=0;c<channels;c++)value+=audio[at*channels+c];short v=(short)(Mathf.Clamp(value/channels,-1,1)*32767);pcm[2*i]=(byte)v;pcm[2*i+1]=(byte)(v>>8);}
            Status="Đang nhận diện tiếng Việt";decoding=Task.Run(()=>DecodePcm(pcm));
        }
        public VoiceLoudness AnalyzeAudio(float[] samples,int rate,int channels=1)=>VoiceLevelAnalyzer.Analyze(samples,rate,channels,mediumThreshold,highThreshold,inputGain,syllableGap);
        public string DecodePcm(byte[] pcm)
        {
            lock(nativeLock)
            {
                if(model==IntPtr.Zero||disposed)throw new InvalidOperationException("Vosk chưa sẵn sàng.");
                var rec=useCommandGrammar?vosk_recognizer_new_grm(model,16000,Grammar):vosk_recognizer_new(model,16000);if(rec==IntPtr.Zero)throw new Exception("Không tạo được recognizer.");
                try{vosk_recognizer_accept_waveform(rec,pcm,pcm.Length);var pointer=vosk_recognizer_final_result(rec);int length=0;while(Marshal.ReadByte(pointer,length)!=0)length++;var bytes=new byte[length];Marshal.Copy(pointer,bytes,0,length);return Encoding.UTF8.GetString(bytes);}
                finally{vosk_recognizer_free(rec);}
            }
        }
        public string Dispatch(string text)
        {
            // Text alone never inherits loudness from an earlier microphone recording.
            return DispatchWithAudio(text,default);
        }
        public string DispatchWithAudio(string text,VoiceLoudness audio)
        {
            LastText=text;LastAudio=audio;string clean=" "+RemoveMarks(text.ToLowerInvariant()).Replace(","," ").Replace("."," ")+" ";
            bool help=clean.Contains("cuu")||clean.Contains("cong an oi")||clean.Contains("canh sat oi")||clean.Contains("giup toi");
            if(help)
            {
                bool enough=audio.CanCall(requiredHighSeconds,minimumCallDuration);
                LastIntent=enough?"help":"help-too-quiet";
                if(enough&&day.police)day.police.RequestHelp();
                else day.hud.Notify($"Cảnh sát chưa nghe: cần mức CAO đủ {requiredHighSeconds:0.0} giây. Lần này {audio.longestHigh:0.0} giây cao. Giữ V và gọi ‘cứu với’. ");
                return LastIntent;
            }
            var member=day.tasks?day.tasks.staff.FirstOrDefault(s=>clean.Contains(" "+RemoveMarks(s.displayName.ToLowerInvariant())+" "))??day.employee.GetComponent<StaffMember>():null;
            var worker=member?member.worker:day.employee;
            if(clean.Contains("dung lai")||clean.Contains("dung viec")||clean.Contains("nghi tay")){LastIntent="staff-stop";if(member)member.SetPaused(true);else if(worker)worker.Pause();}
            else if(clean.Contains("tiep tuc")||clean.Contains("lam tiep")){LastIntent="staff-resume";if(member)member.SetPaused(false);else if(worker)worker.Resume();}
            else if(clean.Contains("dung ")||clean.Contains("khong ")||clean.Contains("chua can")){LastIntent="unknown";day.hud.Notify("Chưa giao việc. Nói ‘dừng lại’ để tạm dừng nhân viên.");}
            else
            {
                StaffRole role=clean.Contains("phu trach bep")?StaffRole.Kitchen:clean.Contains("nhan order")||clean.Contains("phu trach order")?StaffRole.Order:clean.Contains("don dep")||clean.Contains("lau ban")||clean.Contains("quet nha")||clean.Contains("lau nha")||clean.Contains("lau kinh")?StaffRole.Cleaning:clean.Contains("xep kho")||clean.Contains("phu trach kho")?StaffRole.Stock:StaffRole.None;
                if(role!=StaffRole.None&&member){member.SetRole(role);LastIntent="role-"+role;return LastIntent;}
                EmployeeJob job=EmployeeJob.None;
                bool burger=clean.Contains("burger")||clean.Contains("bo go")||clean.Contains("bo gio")||clean.Contains("banh");
                if(clean.Contains("giao")||clean.Contains("mang ra")||clean.Contains("phuc vu"))job=EmployeeJob.DeliverBurger;
                else if(clean.Contains("nuong")||clean.Contains("chien thit"))job=EmployeeJob.CookMeat;
                else if((clean.Contains("lam")||clean.Contains("che bien"))&&burger)job=EmployeeJob.MakeBurger;
                else if(clean.Contains("lay")||clean.Contains("mang")||clean.Contains("dem"))
                {
                    if(clean.Contains("thit")||clean.Contains("bo "))job=EmployeeJob.FetchBeef;
                    else if(clean.Contains("rau"))job=EmployeeJob.FetchLettuce;
                    else if(clean.Contains("sot"))job=EmployeeJob.FetchSauce;
                    else if(burger)job=EmployeeJob.FetchBun;
                }
                if(job!=EmployeeJob.None&&worker){LastIntent="staff-"+job;if(member&&member.IsBusy)worker.Say("Em đang làm việc đã nhận. Dùng bảng phân công để đổi vị trí.");else{if(member)member.SetRole(StaffRole.None);worker.Assign(job);}}
                else if(clean.Contains("don hang")||clean.Contains("chao")){LastIntent="order";day.hud.Notify(day.customers.GreetNearest());}
                else{LastIntent="unknown";day.hud.Notify("Lan nhận việc: ‘nướng thịt’, ‘làm bánh burger’, ‘giao burger’, ‘lấy rau’, ‘dừng lại’, ‘tiếp tục’. Đóng/mở quán bằng O.");}
            }
            return LastIntent;
        }
        static string RemoveMarks(string s){var b=new StringBuilder();foreach(char c in s.Normalize(NormalizationForm.FormD))if(System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.NonSpacingMark)b.Append(c=='đ'?'d':c);return b.ToString().Normalize(NormalizationForm.FormC);}
        void OnDestroy()
        {
            disposed=true;if(clip){Microphone.End(device);Destroy(clip);}lock(nativeLock){if(model!=IntPtr.Zero){vosk_model_free(model);model=IntPtr.Zero;}else if(loading!=null&&loading.IsCompletedSuccessfully&&loading.Result!=IntPtr.Zero)vosk_model_free(loading.Result);}
        }
    }
}
