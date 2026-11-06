using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    [RequireComponent(typeof(Image))]
    public sealed class UiUnitInfoIcon : BbxUiItem, IMeshModifier
    {
        private static readonly Vector2[] Head={
            new(-8,4),new(-11,9),new(-11,16),new(-8,21),new(-3,23),
            new(3,23),new(8,21),new(11,16),new(11,9),new(8,4),new(3,2),new(-3,2)};
        private static readonly Vector2[] Shoulders={
            new(-17,-23),new(-15,-12),new(-12,-5),new(-8,-2),
            new(8,-2),new(12,-5),new(15,-12),new(17,-23)};
        public void ModifyMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=((RectTransform)transform).rect;
            var scale=new Vector2(rect.width/40,rect.height/50);var tint=GetComponent<Image>().color;
            Fill(mesh,Head,rect.center,scale,tint);Fill(mesh,Shoulders,rect.center,scale,tint);
        }
        private static void Fill(VertexHelper mesh,Vector2[] points,Vector2 center,Vector2 scale,Color tint)
        {
            int start=mesh.currentVertCount;
            foreach(var point in points)mesh.AddVert(center+Vector2.Scale(point,scale),tint,Vector2.zero);
            for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(start,start+i,start+i+1);
        }
        public void ModifyMesh(Mesh mesh)
        {
            using(var helper=new VertexHelper()){ModifyMesh(helper);helper.FillMesh(mesh);}
        }
    }
}
