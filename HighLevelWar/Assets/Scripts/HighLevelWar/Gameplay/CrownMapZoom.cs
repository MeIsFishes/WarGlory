using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Shared map navigation and the independent texture resolution budget.</summary>
    public static class CrownMapZoom
    {
        public const float Minimum=.25f,Maximum=6f;
        public const float CellPixels=48f,ArtResolutionZoom=3f;
        private static readonly float[] steps={.25f,.5f,.75f,1f,1.5f,3f,6f};

        public static float Clamp(float scale)=>Mathf.Clamp(scale,Minimum,Maximum);

        public static float Scroll(float current,float delta,float speed)
            =>Clamp(current*Mathf.Pow(1.12f,delta*speed));

        public static Vector2 AnchorPosition(Vector2 origin,Vector2 pointer,float before,float after)
            =>pointer+(origin-pointer)*(after/before);

        public static float Step(float current,bool increase)
        {
            if(increase)
            {
                foreach(float step in steps)if(step>current+.0001f)return step;
                return Maximum;
            }
            for(int i=steps.Length-1;i>=0;i--)if(steps[i]<current-.0001f)return steps[i];
            return Minimum;
        }
    }
}
