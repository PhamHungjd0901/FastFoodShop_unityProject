using UnityEngine;
public sealed class CyclingPreview : MonoBehaviour
{
    public Animator rider;
    public string[] states;
    public void Play(int index)
    {
        if(!rider||index<0||index>=states.Length)return;
        var contact=rider.GetComponent<CyclingContact>();
        var state=CyclingContact.ResolveState(states[index]);
        if(contact)contact.RequestState(state);
        rider.CrossFadeInFixedTime(state,.3f,0,0);
    }
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(15,15,290,195),GUI.skin.box);
        GUILayout.Label("IUH · XEM THỬ ĐẠP XE");
        foreach(var state in states)
        {
            string label=state==CyclingContact.StoppedState?"Dừng / Chờ · chống một chân":state.Contains("Pedal")?"Đạp xe":state.Contains("To_Riding")?"Bắt đầu đạp":"Ngã sang phải";
            if(GUILayout.Button(label,GUILayout.Height(30)))Play(System.Array.IndexOf(states,state));
        }
        GUILayout.EndArea();
    }
}
