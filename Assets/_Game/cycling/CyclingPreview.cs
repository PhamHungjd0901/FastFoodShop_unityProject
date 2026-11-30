using UnityEngine;
public sealed class CyclingPreview : MonoBehaviour
{
    public Animator rider;
    public string[] states;
    public void Play(int index)
    {
        if(!rider||index<0||index>=states.Length)return;
        rider.CrossFadeInFixedTime(states[index],.15f,0,0);
    }
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(15,15,260,230),GUI.skin.box);
        GUILayout.Label("IUH · XEM THỬ ĐẠP XE");
        foreach(var state in states)
        {
            string label=state.Contains("Pedal")?"Đạp xe":state.Contains("To_Riding")?"Bắt đầu đạp":state.Contains("To_Stop")?"Dừng xe":state.Contains("Death")?"Ngã sang phải":"Đứng chờ với xe";
            if(GUILayout.Button(label,GUILayout.Height(30)))Play(System.Array.IndexOf(states,state));
        }
        GUILayout.EndArea();
    }
}
