using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;
namespace HighLevelWar
{
    [RequireComponent(typeof(Image))]
    public sealed class UiGearIcon : BbxUiItem, IMeshModifier
    {
        public void ModifyMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=((RectTransform)transform).rect;
            float scale=Mathf.Min(rect.width,rect.height)*.5f;var tint=GetComponent<Image>().color;
            const int count=64;
            for(int i=0;i<count;i++)
            {
                float angle=i*Mathf.PI*2/count;
                var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float radius=i%8>=2 && i%8<=5?1:.79f;
                mesh.AddVert(rect.center+axis*(scale*.4f),tint,Vector2.zero);
                mesh.AddVert(rect.center+axis*(scale*radius),tint,Vector2.zero);
            }
            for(int i=0;i<count;i++)
            {int a=i*2,b=((i+1)%count)*2;mesh.AddTriangle(a,b,a+1);mesh.AddTriangle(a+1,b,b+1);}
        }
        public void ModifyMesh(Mesh mesh)
        {using(var helper=new VertexHelper()){ModifyMesh(helper);helper.FillMesh(mesh);}}
    }
}
