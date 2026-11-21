using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    public static class CrownUnitStatusUiLayout
    {
        public static void Add(CrownUnitView v)
        {
            var bars=CrownUiEditor.Rect("StatusBars",v.UnitFooter,0,-22.5f,32,8);
            bars.pivot=new Vector2(.5f,0);
            var list=bars.gameObject.AddComponent<VerticalLayoutGroup>();
            list.childAlignment=TextAnchor.LowerCenter;list.spacing=1;
            list.childControlWidth=list.childControlHeight=false;
            list.childForceExpandWidth=list.childForceExpandHeight=false;
            v.SpTrack=CrownUiEditor.Image("SpTrack",bars,0,0,32,2,new Color(.02f,.08f,.16f));
            v.SpTrail=CrownUiEditor.Image("SpTrail",v.SpTrack.transform,1,0,30,1,new Color(.15f,.55f,1,.45f));v.SpTrail.enabled=false;v.SpTrail.raycastTarget=false;
            v.SpTrail.rectTransform.anchorMin=v.SpTrail.rectTransform.anchorMax=new Vector2(0,.5f);v.SpTrail.rectTransform.pivot=new Vector2(0,.5f);
            v.SpFill=CrownUiEditor.Image("SpFill",v.SpTrack.transform,1,0,30,1,new Color(.15f,.55f,1));
            v.SpFill.rectTransform.anchorMin=v.SpFill.rectTransform.anchorMax=new Vector2(0,.5f);v.SpFill.rectTransform.pivot=new Vector2(0,.5f);
            // Hierarchy order is the displayed order; inactive bars take no list space.
            foreach(var track in new[]{v.HealthTrack,v.ShieldTrack})
            {
                track.transform.SetParent(bars,false);track.rectTransform.sizeDelta=new Vector2(32,2);
            }
            v.PreviewGuaranteed=new Image[3];v.PreviewPossible=new Image[3];
            var tracks=new[]{v.HealthTrack,v.ShieldTrack,v.SpTrack};
            for(int i=0;i<tracks.Length;i++)
            {
                v.PreviewPossible[i]=CrownUiEditor.Image("PreviewPossible",tracks[i].transform,1,0,0,1,Color.clear);
                v.PreviewGuaranteed[i]=CrownUiEditor.Image("PreviewGuaranteed",tracks[i].transform,1,0,0,1,Color.clear);
                foreach(var image in new[]{v.PreviewPossible[i],v.PreviewGuaranteed[i]})
                {image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(0,.5f);image.rectTransform.pivot=new Vector2(0,.5f);image.raycastTarget=false;image.enabled=false;}
            }
            var stats=CrownUiEditor.Rect("AltStats",v.UnitFooter,0,0,48,48);v.AltStats=stats.gameObject;
            v.StatIcons=new RawImage[4];v.StatValues=new TextMeshProUGUI[4];
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_AttributeIcons.png");
            var droplet=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Crown/Art/UI/Crown_SpDroplet.png");
            var positions=new[]{new Vector2(14,-5),new Vector2(-14,-5),new Vector2(0,-5),new Vector2(14,14)};
            int[] slots={0,1,-1,3};
            for(int i=0;i<4;i++)
            {
                var pos=positions[i];var image=CrownUiEditor.Rect("Icon"+i,stats,pos.x,pos.y,18,18).gameObject.AddComponent<RawImage>();v.StatIcons[i]=image;image.raycastTarget=false;
                // The atlas badges contain more transparent padding than the standalone droplet.
                if(i==2)image.rectTransform.sizeDelta=new Vector2(14.4f,14.4f);
                image.texture=i==2?droplet:atlas;image.uvRect=i==2?new Rect(.08f,.02f,.84f,.96f):new Rect((slots[i]%3)/3f,slots[i]<3?.5f:0,1/3f,.5f);
                image.color=i==1?new Color(.65f,.9f,1):Color.white;
                var text=CrownUiEditor.Text("Value"+i,image.transform,"",0,0,14,14,11);v.StatValues[i]=text;
                text.font=CrownUiEditor.SerifFont();text.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();text.color=Color.white;text.alignment=TextAlignmentOptions.Center;text.enableWordWrapping=false;
                text.enableAutoSizing=true;text.fontSizeMin=2;text.fontSizeMax=11;text.overflowMode=TextOverflowModes.Masking;text.UpdateMeshPadding();
            }
            stats.gameObject.SetActive(false);v.Status.enabled=v.StatusBacking.enabled=false;
            v.TemporaryShieldBadge=CrownUiEditor.Rect("TemporaryShieldBadge",v.UnitFooter,-14,5,24,10);
            v.TemporaryShieldIcon=CrownUiEditor.Rect("Shield",v.TemporaryShieldBadge,-7,0,10,10).gameObject.AddComponent<RawImage>();
            v.TemporaryShieldIcon.texture=atlas;v.TemporaryShieldIcon.uvRect=new Rect(1f/3f,.5f,1f/3f,.5f);
            v.TemporaryShieldIcon.color=new Color(1,.84f,.4f);v.TemporaryShieldIcon.raycastTarget=false;
            v.TemporaryShieldValue=CrownUiEditor.Text("Value",v.TemporaryShieldBadge,"",4,0,16,10,10);
            v.TemporaryShieldValue.fontSharedMaterial=CrownUiEditor.FeedbackTextMaterial();
            v.TemporaryShieldValue.enableAutoSizing=true;v.TemporaryShieldValue.fontSizeMin=2;v.TemporaryShieldValue.fontSizeMax=10;
            v.TemporaryShieldValue.overflowMode=TextOverflowModes.Masking;
            v.TemporaryShieldValue.enableWordWrapping=false;v.TemporaryShieldValue.raycastTarget=false;
            v.TemporaryShieldBadge.gameObject.SetActive(false);
        }
    }
}
