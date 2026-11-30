using UnityEngine;

/// <summary>Optional animation selector for the IUH character preview scene.</summary>
public class IUHAnimationPreview : MonoBehaviour
{
    public Animator animator;
    public string[] animationStates;
    public bool showControls;
    public bool autoCycle;
    int selected;
    float timer;
    Vector2 scroll;
    void Update()
    {
        if (!autoCycle || animationStates == null || animationStates.Length == 0) return;
        timer += Time.deltaTime;
        if(timer > 6) { timer=0; Play((selected+1)%animationStates.Length); }
    }
    public void Play(int index)
    {
        if (!animator || animationStates == null || index<0 || index>=animationStates.Length) return;
        selected=index; timer=0;
        animator.SetInteger("Motion",index);
        animator.CrossFadeInFixedTime(animationStates[index],.18f,0,0);
    }
    void OnGUI()
    {
        if(!showControls || animationStates == null) return;
        GUILayout.BeginArea(new Rect(18,18,275,Mathf.Min(Screen.height-36,650)),GUI.skin.box);
        GUILayout.Label("IUH · STUDENT CHARACTER");
        GUILayout.Label("Gray / Red sports uniform");
        autoCycle=GUILayout.Toggle(autoCycle,"Auto preview · 6 seconds / animation");
        scroll=GUILayout.BeginScrollView(scroll);
        for(int i=0;i<animationStates.Length;i++)
            if(GUILayout.Button((i==selected?"▶ ":"")+animationStates[i],GUILayout.Height(29))) Play(i);
        GUILayout.EndScrollView(); GUILayout.EndArea();
    }
}
