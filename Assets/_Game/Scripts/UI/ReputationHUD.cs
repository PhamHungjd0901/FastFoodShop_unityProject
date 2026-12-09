using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    [DisallowMultipleComponent]
    public sealed class ReputationHUD:MonoBehaviour
    {
        CanvasGroup group;
        Image fill;
        TMP_Text title,details;
        public float DisplayedValue=>fill?fill.fillAmount:0;
        public string DisplayedTitle=>title?title.text:"";

        public void Refresh(CustomerReputation reputation,TMP_FontAsset font)
        {
            if(!reputation)return;
            if(!group)Build(font?font:TMP_Settings.defaultFontAsset);
            group.alpha=GameMenuUI.IsOpen||ControlsMenu.IsOpen||PlayerInventory.IsOpen||CityDialogueUI.IsOpen||IngredientStockUI.IsOpen?0:1;
            fill.fillAmount=Mathf.Clamp01(reputation.satisfaction);
            fill.color=Color.Lerp(new Color(.94f,.32f,.23f),new Color(.25f,.88f,.57f),fill.fillAmount);
            title.text="UY TÍN CỬA HÀNG  "+(reputation.reviews>0?Mathf.RoundToInt(fill.fillAmount*100)+"%":"--");
            details.text=reputation.reviews>0?$"{reputation.reviews} đánh giá · {reputation.happy} tốt · {reputation.unhappy} chưa tốt":"Mới mở · chưa có đánh giá";
        }

        void Build(TMP_FontAsset font)
        {
            var root=Rect("Store reputation HUD",transform,Vector2.zero,Vector2.zero);
            var canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=90;
            var scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,800);scaler.matchWidthOrHeight=.7f;
            group=root.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
            var panel=Rect("Uy tín cửa hàng",root,new Vector2(18,-68),new Vector2(308,84));
            var background=panel.gameObject.AddComponent<Image>();background.color=new Color(.04f,.10f,.12f,.9f);background.raycastTarget=false;
            title=Label("Uy tín",panel,font,new Vector2(12,-8),new Vector2(286,24),18);
            var track=Rect("Thanh uy tín",panel,new Vector2(12,-38),new Vector2(284,10));
            var trackImage=track.gameObject.AddComponent<Image>();trackImage.color=new Color(.19f,.26f,.28f);trackImage.raycastTarget=false;
            var bar=Rect("Mức uy tín",track,Vector2.zero,Vector2.zero);
            bar.anchorMin=Vector2.zero;bar.anchorMax=Vector2.one;bar.offsetMin=bar.offsetMax=Vector2.zero;
            fill=bar.gameObject.AddComponent<Image>();fill.raycastTarget=false;
            fill.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),Vector2.one*.5f);
            fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;
            details=Label("Đánh giá",panel,font,new Vector2(12,-54),new Vector2(286,22),14);
        }

        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        static TMP_Text Label(string name,Transform parent,TMP_FontAsset font,Vector2 position,Vector2 size,int fontSize)
        {
            var text=Rect(name,parent,position,size).gameObject.AddComponent<TextMeshProUGUI>();
            text.font=font;text.fontSize=fontSize;text.color=new Color(.9f,.96f,.94f);text.alignment=TextAlignmentOptions.MidlineLeft;text.raycastTarget=false;return text;
        }
        void OnDestroy(){if(fill&&fill.sprite)Destroy(fill.sprite);}
    }
}
