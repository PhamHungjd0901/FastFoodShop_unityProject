using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    // A realtime cinematic: simulation remains paused by GameMenuUI while this
    // camera and a disposable copy of Han run on unscaled time.
    [DefaultExecutionOrder(200)]
    public sealed class HanStoryIntro:MonoBehaviour
    {
        public const float Duration=60;
        public bool Playing {get;private set;}
        public bool Paused {get;set;}
        public float Elapsed {get;private set;}
        public int Shot {get;private set;}=-1;
        public bool HasAnimatedActor=>actor;
        public bool HasCookingProps=>preview&&preview.props;
        public Camera CinematicCamera=>cinema;
        public string Subtitle=>subtitle?subtitle.text:"";
        static readonly float[] Cuts={0,8,18,30,43,52,60};
        static readonly string[] Chapters={"MỘT TIN NHẮN","QUÁN NHỎ, NỢ LỚN","BẮT ĐẦU TỪ CĂN BẾP","MỖI ĐƠN HÀNG ĐỀU QUAN TRỌNG","KHU PHỐ KHÔNG NGỦ","CÂU CHUYỆN CỦA HÂN"};
        static readonly string[] Lines={
            "Người ta bắt đầu ngày mới bằng một ly cà phê.\nCòn tôi… bằng một khoản nợ một trăm nghìn đô.",
            "Tôi cứ nghĩ mở một quán ăn nhỏ sẽ giúp mình đổi đời.\nGiờ thì đúng là đổi đời thật… thành con nợ.",
            "“Một burger, khoai chiên với nước nhé!”\nCó ngay! …Hy vọng là vậy.",
            "Ra món nhanh. Giữ quán sạch. Làm khách hài lòng.\nMỗi đơn hàng là một bước để tôi thoát khỏi khoản nợ này.",
            "Nhưng ở khu phố này…\nđâu phải ai bước vào quán cũng để mua đồ ăn.",
            "Được rồi. Một trăm nghìn đô thì cũng bắt đầu\ntừ chiếc burger đầu tiên thôi."
        };
        readonly List<Camera> previousCameras=new List<Camera>();
        readonly List<Renderer> hiddenPlayer=new List<Renderer>();
        readonly List<Canvas> previousCanvases=new List<Canvas>();
        readonly List<AudioClip> clips=new List<AudioClip>();
        ShopDay day;Action completed;
        GameObject stage,ui;
        Transform hero;
        Transform guest,punk,servingPlate,workContact;
        Animator actor;
        CookingActionPreview preview;
        CookingMotionLibrary library;
        Camera cinema;
        Light sun,fillLight;float oldIntensity;Quaternion oldSun;
        TMP_Text chapter,subtitle,card,progress;
        Image fade,progressFill;
        AudioSource music,effects;
        Vector3 outside,anchor,look;
        Quaternion facing;
        int cookingSegment=-1;
        bool cleaned;

        public void Play(ShopDay owner,TMP_FontAsset font,Action onComplete)
        {
            if(Playing)return;
            day=owner;completed=onComplete;Playing=true;
            try
            {
                BuildUI(font);
                if(CityLifeController.Current&&CityLifeController.Current.Ready)StartSequence();
                else StartCoroutine(AfterSceneStarts());
            }
            catch(Exception error)
            {
                Debug.LogException(error);Finish();
            }
        }
        IEnumerator AfterSceneStarts()
        {
            // ShopDay.Start runs before street actors and CityLifeController.Start.
            yield return null;
            if(Playing)StartSequence();
        }
        void StartSequence()
        {
            try{BuildWorld();BuildAudio();Seek(0);}
            catch(Exception error){Debug.LogException(error);Finish();}
        }

        void BuildWorld()
        {
            stage=new GameObject("INTRO / Temporary actors and camera");stage.SetActive(false);
            var third=day.burger.carry.GetComponent<IUHThirdPerson>();
            outside=day.customers.entrance+Vector3.back*3;
            outside.y=day.burger.carry.transform.position.y;
            if(third&&third.visual)
            {
                hero=CloneVisual(third.visual.gameObject,"Hân / Intro");
                actor=hero.GetComponentInChildren<Animator>(true);
                hero.SetPositionAndRotation(outside,Quaternion.identity);
            }
            library=day.customers.cookingMotions;
            if(actor&&library&&library.handProps)
            {
                preview=stage.AddComponent<CookingActionPreview>();preview.enabled=false;
                preview.actor=actor;preview.clips=library.entries;
                var props=Instantiate(library.handProps,stage.transform);
                preview.props=props.GetComponent<CookingPropContact>();
                preview.props.actor=actor;preview.props.npc=null;preview.props.preview=preview;
                var mouth=new GameObject("Intro mouth").transform;mouth.SetParent(actor.GetBoneTransform(HumanBodyBones.Head),false);mouth.localPosition=new Vector3(0,.015f,.09f);
                preview.props.mouth=mouth;props.SetActive(false);
                workContact=new GameObject("Intro work contact").transform;workContact.SetParent(stage.transform,false);
                if(preview.props.tools)preview.props.tools.workPointOverride=workContact;
                BuildServingPlate();
            }
            var config=day.GetComponent<CityLifeController>()?.config;
            if(config&&config.citizenPrefabs!=null&&config.citizenPrefabs.Length>0)guest=CloneVisual(config.citizenPrefabs[0],"Intro customer");
            if(config&&config.punkPrefab)punk=CloneVisual(config.punkPrefab,"Intro Punk");
            foreach(var extra in new[]{guest,punk})if(extra)
            {var animator=extra.GetComponentInChildren<Animator>();if(animator){animator.runtimeAnimatorController=day.customers.walkingController;animator.updateMode=AnimatorUpdateMode.UnscaledTime;}extra.gameObject.SetActive(false);}
            foreach(var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
                if(!animator.transform.IsChildOf(stage.transform))
                    foreach(var renderer in animator.GetComponentsInChildren<Renderer>(true))
                        if(renderer.enabled&&!hiddenPlayer.Contains(renderer)){hiddenPlayer.Add(renderer);renderer.enabled=false;}
            foreach(var traffic in FindObjectsByType<TownMotorbikes>(FindObjectsSortMode.None))
                foreach(var renderer in traffic.GetComponentsInChildren<Renderer>(true))
                    if(renderer.enabled&&!hiddenPlayer.Contains(renderer)){hiddenPlayer.Add(renderer);renderer.enabled=false;}
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if(canvas.enabled&&!canvas.transform.IsChildOf(ui.transform)){previousCanvases.Add(canvas);canvas.enabled=false;}
            foreach(var camera in Camera.allCameras)
                if(camera.enabled&&camera.targetTexture==null){previousCameras.Add(camera);camera.enabled=false;}
            cinema=new GameObject("Intro camera").AddComponent<Camera>();cinema.transform.SetParent(stage.transform,false);
            cinema.clearFlags=CameraClearFlags.Skybox;cinema.backgroundColor=new Color(.04f,.07f,.09f);cinema.fieldOfView=42;
            cinema.nearClipPlane=.05f;cinema.farClipPlane=800;cinema.depth=100;cinema.cullingMask=~0;
            var lamp=new GameObject("Intro face fill");lamp.transform.SetParent(cinema.transform,false);
            fillLight=lamp.AddComponent<Light>();fillLight.type=LightType.Point;fillLight.range=7;fillLight.intensity=2;fillLight.color=new Color(1,.86f,.7f);
            sun=day.sun;if(sun){oldIntensity=sun.intensity;oldSun=sun.transform.rotation;sun.intensity=1.15f;sun.transform.rotation=Quaternion.Euler(48,-30,0);}
            stage.SetActive(true);
            if(actor){actor.updateMode=AnimatorUpdateMode.UnscaledTime;actor.applyRootMotion=false;actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;actor.Rebind();actor.Play("Idle",0,0);actor.Update(0);}
        }

        Transform CloneVisual(GameObject source,string name)
        {
            var copy=Instantiate(source,stage.transform);copy.name=name;
            foreach(var script in copy.GetComponentsInChildren<MonoBehaviour>(true))DestroyImmediate(script);
            foreach(var camera in copy.GetComponentsInChildren<Camera>(true))DestroyImmediate(camera);
            foreach(var listener in copy.GetComponentsInChildren<AudioListener>(true))DestroyImmediate(listener);
            foreach(var audio in copy.GetComponentsInChildren<AudioSource>(true))DestroyImmediate(audio);
            foreach(var collider in copy.GetComponentsInChildren<Collider>(true))DestroyImmediate(collider);
            foreach(var body in copy.GetComponentsInChildren<Rigidbody>(true))DestroyImmediate(body);
            return copy.transform;
        }

        void Update()
        {
            if(!Playing||!cinema)return;
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame){Skip();return;}
            Seek(Paused?Elapsed:Elapsed+Time.unscaledDeltaTime);
            if(Elapsed>=Duration)Finish();
        }

        public void Seek(float seconds)
        {
            if(!Playing)return;
            Elapsed=Mathf.Clamp(seconds,0,Duration);
            if(sun){sun.intensity=1.15f;sun.transform.rotation=Quaternion.Euler(48,-30,0);}
            int shot=0;while(shot<5&&Elapsed>=Cuts[shot+1])shot++;
            if(Shot!=shot){Shot=shot;EnterShot();}
            float local=Elapsed-Cuts[Shot],length=Cuts[Shot+1]-Cuts[Shot];
            float blend=Mathf.SmoothStep(0,1,local/length);
            if(Shot==2)SetCooking(local<4?CookingTestAction.CuttingLoop:local<8?CookingTestAction.Grilling:CookingTestAction.Pouring);
            Vector3 from,to;
            if(Shot==0){from=anchor+facing*new Vector3(-1.25f,1.55f,1.7f);to=anchor+facing*new Vector3(-.8f,1.5f,1.3f);}
            else if(Shot==1){from=outside+new Vector3(-6,4,-7);to=outside+new Vector3(-3,2.5f,-5);}
            else if(Shot==2){from=anchor+facing*new Vector3(-1.1f,1.55f,1.5f);to=anchor+facing*new Vector3(-.75f,1.45f,1.25f);}
            else if(Shot==3){from=anchor+facing*new Vector3(-2,1.6f,2);to=anchor+facing*new Vector3(-1.4f,1.5f,1.7f);}
            else if(Shot==4){from=outside+new Vector3(8,4,-6);to=outside+new Vector3(4.5f,2.1f,-3);}
            else{from=anchor+new Vector3(-2,1.65f,-3.8f);to=anchor+new Vector3(-1.1f,1.55f,-2.6f);}
            cinema.transform.position=Vector3.Lerp(from,to,blend);cinema.transform.LookAt(look);
            float edge=Mathf.Min(local,length-local);
            fade.color=new Color(0,0,0,1-Mathf.Clamp01(edge/.55f));
            progress.text=$"{Mathf.FloorToInt(Elapsed):00} / 60";
            progressFill.fillAmount=Elapsed/Duration;
            if(preview&&preview.Ready)preview.Scrub(local%Mathf.Max(.01f,preview.Duration));
        }

        void EnterShot()
        {
            if(preview){preview.ReleaseGraph();if(preview.props)preview.props.gameObject.SetActive(false);}
            cookingSegment=-1;
            anchor=outside;facing=Quaternion.Euler(0,180,0);
            if(Shot==2)
            {
                var lane=FindObjectsByType<CookingLane>(FindObjectsSortMode.None).FirstOrDefault(l=>l.workflow==day.burger)??FindFirstObjectByType<CookingLane>();
                if(lane)
                {
                    anchor=lane.Approach(BurgerAction.Workbench);
                    var delta=lane.MotionContact(BurgerAction.Workbench)-anchor;delta.y=0;
                    if(delta.sqrMagnitude>.01f)facing=Quaternion.LookRotation(delta);
                }
            }
            if(Shot==3){anchor=day.customers.queues[1]+Vector3.forward*1.1f;facing=Quaternion.Euler(0,180,0);}
            if(hero)hero.SetPositionAndRotation(anchor,facing);
            if(workContact)
            {
                var point=anchor+facing*new Vector3(0,1.25f,.56f);
                if(Physics.Raycast(point+Vector3.up*1.5f,Vector3.down,out var surface,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&surface.point.y>anchor.y+.5f)point.y=surface.point.y+.025f;
                workContact.position=point;
            }
            if(guest){guest.gameObject.SetActive(Shot==3);guest.SetPositionAndRotation(anchor+facing*new Vector3(0,0,1.7f),facing*Quaternion.Euler(0,180,0));}
            if(punk){punk.gameObject.SetActive(Shot==4);punk.SetPositionAndRotation(outside+Vector3.right*3,Quaternion.Euler(0,225,0));}
            if(servingPlate)servingPlate.gameObject.SetActive(Shot==3);
            if(actor){actor.Rebind();actor.Play("Idle",0,0);actor.Update(0);}
            look=Shot==1||Shot==4?day.customers.entrance+Vector3.up*1.7f:anchor+Vector3.up*1.25f;
            chapter.text=Chapters[Shot];subtitle.text="<color=#F0C487>HÂN</color>  "+Lines[Shot];
            card.text=Shot==0?"<size=20>THÔNG BÁO KHOẢN VAY</size>\n<color=#F0C487><size=54>$100.000</size></color>\nMột quán nhỏ. Một cơ hội làm lại.":
                Shot==5?$"<size=44>HÂN</size>\nQUÁN NHỎ, NỢ LỚN\n\n<size=20>NGÀY 1 · Mục tiêu lãi ${day.GetComponent<GameOutcome>().DailyTargetFor(1):N0}\nMỗi ngày tăng ${day.GetComponent<GameOutcome>().DailyTargetFor(2)-day.GetComponent<GameOutcome>().DailyTargetFor(1):N0} · Trả hết nợ để chiến thắng</size>":"";
            if(Shot==3){SetCooking(CookingTestAction.SelfServing);Tone(880,.15f);}
            if(Shot==0)Tone(660,.35f);
            if(Shot==4)Tone(120,.6f);
        }

        void SetCooking(CookingTestAction action)
        {
            if(!preview||!library||cookingSegment==(int)action)return;
            int index=Array.FindIndex(library.entries,e=>e.action==action&&e.clip);
            if(index<0)return;
            cookingSegment=(int)action;preview.props.gameObject.SetActive(true);preview.Select(index);
        }

        void BuildServingPlate()
        {
            servingPlate=new GameObject("Intro plated burger").transform;servingPlate.SetParent(stage.transform,false);
            var dish=GameObject.CreatePrimitive(PrimitiveType.Cylinder);DestroyImmediate(dish.GetComponent<Collider>());dish.transform.SetParent(servingPlate,false);dish.transform.localScale=new Vector3(.32f,.009f,.32f);
            var reference=preview.props.bowl.GetComponentInChildren<Renderer>();if(reference)dish.GetComponent<Renderer>().sharedMaterial=reference.sharedMaterial;
            if(library.customerBurger)
            {
                var burger=Instantiate(library.customerBurger,servingPlate);
                foreach(var collider in burger.GetComponentsInChildren<Collider>(true))DestroyImmediate(collider);
                var renderers=burger.GetComponentsInChildren<Renderer>(true);
                if(renderers.Length>0)
                {
                    var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    burger.transform.localScale*=.15f/Mathf.Max(.01f,Mathf.Max(bounds.size.x,bounds.size.z));
                    bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    burger.transform.position+=servingPlate.position+Vector3.up*.012f-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                }
            }
            servingPlate.gameObject.SetActive(false);
        }
        void LateUpdate()
        {
            if(!Playing||Shot!=3||!servingPlate||!preview||!preview.props)return;
            var center=anchor+facing*new Vector3(0,1.3f,.42f);
            preview.props.HoldServingPlate(servingPlate,center,facing);
        }

        void BuildUI(TMP_FontAsset font)
        {
            var root=Rect("Hân / Story intro",transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);ui=root.gameObject;
            var canvas=ui.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32010;
            var scaler=ui.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,800);scaler.matchWidthOrHeight=.7f;
            ui.AddComponent<GraphicRaycaster>();
            var top=Rect("Upper letterbox",root,new Vector2(.5f,1),Vector2.zero,new Vector2(0,82));top.anchorMin=new Vector2(0,1);top.anchorMax=Vector2.one;top.pivot=new Vector2(.5f,1);top.gameObject.AddComponent<Image>().color=Color.black;
            var bottom=Rect("Lower letterbox",root,new Vector2(.5f,0),Vector2.zero,new Vector2(0,155));bottom.anchorMin=Vector2.zero;bottom.anchorMax=new Vector2(1,0);bottom.pivot=new Vector2(.5f,0);bottom.gameObject.AddComponent<Image>().color=new Color(0,0,0,.94f);
            chapter=Text("Chapter",root,font,new Vector2(.5f,1),new Vector2(0,-40),new Vector2(1000,35),18);chapter.color=new Color(.94f,.77f,.53f);
            subtitle=Text("Hân's words",root,font,new Vector2(.5f,0),new Vector2(0,91),new Vector2(1040,80),24);
            card=Text("Story card",root,font,new Vector2(.5f,.5f),new Vector2(0,40),new Vector2(920,300),26);
            var shadow=card.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.9f);shadow.effectDistance=new Vector2(2,-2);
            var skip=Rect("Bỏ qua",root,new Vector2(1,0),new Vector2(-110,30),new Vector2(180,42));
            skip.gameObject.AddComponent<Image>().color=new Color(.12f,.24f,.25f,.95f);
            var button=skip.gameObject.AddComponent<Button>();button.onClick.AddListener(Skip);
            Text("Skip label",skip,font,new Vector2(.5f,.5f),Vector2.zero,new Vector2(178,40),18).text="Bỏ qua  [Esc]";
            progress=Text("Time",root,font,new Vector2(0,0),new Vector2(85,30),new Vector2(130,30),16);progress.color=new Color(.65f,.73f,.73f);
            var line=Rect("Progress",root,new Vector2(.5f,0),Vector2.zero,new Vector2(0,3));line.anchorMin=Vector2.zero;line.anchorMax=new Vector2(1,0);line.pivot=new Vector2(.5f,0);
            progressFill=line.gameObject.AddComponent<Image>();progressFill.color=new Color(.94f,.77f,.53f);progressFill.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,2,2),Vector2.one*.5f);progressFill.type=Image.Type.Filled;progressFill.fillMethod=Image.FillMethod.Horizontal;
            var veil=Rect("Cut transition",root,Vector2.one*.5f,Vector2.zero,Vector2.zero);veil.anchorMin=Vector2.zero;veil.anchorMax=Vector2.one;veil.offsetMin=veil.offsetMax=Vector2.zero;
            fade=veil.gameObject.AddComponent<Image>();fade.raycastTarget=false;fade.color=Color.black;
            // Keep skipping available during every fade and title card.
            skip.SetAsLastSibling();
        }

        static RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        static TMP_Text Text(string name,Transform parent,TMP_FontAsset font,Vector2 anchor,Vector2 position,Vector2 size,int fontSize)
        {
            var label=Rect(name,parent,anchor,position,size).gameObject.AddComponent<TextMeshProUGUI>();label.font=font;label.fontSize=fontSize;label.color=Color.white;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;return label;
        }

        void BuildAudio()
        {
            music=stage.AddComponent<AudioSource>();music.ignoreListenerPause=true;music.loop=true;music.volume=.14f;
            effects=stage.AddComponent<AudioSource>();effects.ignoreListenerPause=true;effects.volume=.26f;
            const int rate=22050;var samples=new float[rate*8];
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;float step=t% .5f;float env=Mathf.Exp(-step*9);
                float note=new[]{130.81f,164.81f,196f,146.83f}[(int)(t/2)%4];
                samples[i]=(.32f*Mathf.Sin(2*Mathf.PI*note*t)+.14f*Mathf.Sin(2*Mathf.PI*note*2*t))*env+.08f*Mathf.Sin(2*Mathf.PI*65.4f*t);
            }
            var clip=AudioClip.Create("Han intro / original pulse",samples.Length,1,rate,false);clip.SetData(samples,0);clips.Add(clip);music.clip=clip;music.Play();
        }
        void Tone(float frequency,float duration)
        {
            if(!effects)return;const int rate=22050;var samples=new float[Mathf.CeilToInt(rate*duration)];
            for(int i=0;i<samples.Length;i++){float t=(float)i/rate;samples[i]=Mathf.Sin(t*frequency*Mathf.PI*2)*Mathf.Exp(-t*9)*.6f;}
            var clip=AudioClip.Create("Intro cue",samples.Length,1,rate,false);clip.SetData(samples,0);clips.Add(clip);effects.PlayOneShot(clip);
        }
        public void Skip()=>Finish();
        public void Finish()
        {
            if(!Playing)return;Playing=false;Cleanup();var done=completed;completed=null;done?.Invoke();Destroy(this);
        }
        void Cleanup()
        {
            if(cleaned)return;cleaned=true;
            if(preview)preview.ReleaseGraph();if(cinema)cinema.enabled=false;
            foreach(var camera in previousCameras)if(camera)camera.enabled=true;
            foreach(var canvas in previousCanvases)if(canvas)canvas.enabled=true;
            foreach(var renderer in hiddenPlayer)if(renderer)renderer.enabled=true;
            if(sun){sun.intensity=oldIntensity;sun.transform.rotation=oldSun;}
            if(ui){if(progressFill&&progressFill.sprite)Destroy(progressFill.sprite);ui.SetActive(false);Destroy(ui);}
            if(stage){stage.SetActive(false);Destroy(stage);}
            foreach(var clip in clips)if(clip)Destroy(clip);
        }
        void OnDestroy(){Cleanup();}
    }
}
