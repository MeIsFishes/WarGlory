using BbxCommon.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HighLevelWar
{
    [RequireComponent(typeof(Image))]
    public sealed class UiHelmetIcon : BbxUiItem, IMeshModifier
    {
        // Convex pieces form a right-facing helmet with an open face.
        private static readonly Vector2[] Shell =
        {
            new Vector2(-15,-16.5f),new Vector2(-16,-6),new Vector2(-16,5),
            new Vector2(-13,13),new Vector2(-8,17.5f),new Vector2(-2,19.5f),
            new Vector2(5,18.5f),new Vector2(10,14),new Vector2(12,8),
            new Vector2(7,5),new Vector2(2,-9),new Vector2(-5,-14)
        };
        private static readonly Vector2[] Brow =
        {
            new Vector2(5,9),new Vector2(12,8),new Vector2(16,5),
            new Vector2(16,2),new Vector2(5,2)
        };
        private static readonly Vector2[] Nose =
        {
            new Vector2(12,3),new Vector2(16,3),
            new Vector2(16,-8),new Vector2(13,-7)
        };
        private static readonly Vector2[] Cheek =
        {
            new Vector2(-3,1),new Vector2(5,0),new Vector2(8,-11),
            new Vector2(1,-19.5f),new Vector2(-7,-15)
        };
        private static readonly Vector2[] Visor =
        {
            new Vector2(3,5),new Vector2(16,3),
            new Vector2(16,0),new Vector2(3,2)
        };

        public void ModifyMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=((RectTransform)transform).rect;
            var scale=new Vector2(rect.width/40f,rect.height/44f);
            var tint=GetComponent<Image>().color;
            Fill(mesh,Shell,rect.center,scale,tint);
            Fill(mesh,Brow,rect.center,scale,tint);
            Fill(mesh,Nose,rect.center,scale,tint);
            Fill(mesh,Cheek,rect.center,scale,tint);
            Fill(mesh,Visor,rect.center,scale,new Color(.025f,.09f,.16f,tint.a));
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
