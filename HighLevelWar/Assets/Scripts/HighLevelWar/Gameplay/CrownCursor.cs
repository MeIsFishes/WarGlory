using System;
using BbxCommon;
using BbxCommon.Ui;
using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Reuses imported cursor textures; only edge scrolling reports directional cursor changes.</summary>
    public static class CrownCursor
    {
        private static readonly string[] keys={"Crown_Cursor_Default","Crown_Cursor_Right","Crown_Cursor_Up","Crown_Cursor_Left","Crown_Cursor_Down"};
        private static readonly Texture2D[] textures=new Texture2D[5];
        private static bool initialized;
        private static int applied=-1,panFrame=-1,panIndex;

        public static void Initialize()
        {
            if(initialized)return;
            try
            {
                for(int i=0;i<keys.Length;i++)
                {
                    var sprite=ResourceApi.LoadSprite(keys[i]);
                    if(sprite==null)throw new InvalidOperationException("Missing cursor asset: "+keys[i]);
                    textures[i]=sprite.texture;
                    if(!textures[i].isReadable || textures[i].format!=TextureFormat.RGBA32 || textures[i].mipmapCount!=1)
                        throw new InvalidOperationException("Cursor requires readable RGBA32 without mipmaps: "+keys[i]);
                }
                initialized=true;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.update+=RestoreWhileEditorInactive;
#endif
            }
            catch{Shutdown();throw;}
        }

        public static void ReportEdgePan(Vector2 delta)
        {
            if(delta.sqrMagnitude<.000001f)return;
            panFrame=Time.frameCount;panIndex=DirectionIndex(-delta);
        }

        public static int DirectionIndex(Vector2 direction)
        {
            if(direction.sqrMagnitude<.000001f)return 0;
            int index=0;
            if(Mathf.Abs(direction.x)>.000001f)index=direction.x>0?1:3;
            // Apply vertical after horizontal when both arrive in one report; never combine icons.
            if(Mathf.Abs(direction.y)>.000001f)index=direction.y>0?2:4;
            return index;
        }

        public static Vector2 Hotspot(int index)
        {
            if(index==0)return new Vector2(4,3);
            // SetCursor measures from the texture's top-left. Anchor the outer visible
            // tip, including the rounded outline, rather than the stroke's centerline.
            // These pixels match the imported 32x32 direction textures.
            return index switch
            {
                1=>new Vector2(25,16),
                2=>new Vector2(16,7),
                3=>new Vector2(7,16),
                4=>new Vector2(16,25),
                _=>new Vector2(4,3)
            };
        }

        public static void Tick()
        {
            if(!initialized)return;
            if(!Application.isFocused){RestoreSystemCursor();return;}
#if UNITY_EDITOR
            if(UnityEditor.EditorApplication.isPaused || !UiApi.IsCursorConfinementActive)
            {RestoreSystemCursor();return;}
#endif
            int index=panFrame==Time.frameCount?panIndex:0;
            if(applied==index)return;
            Cursor.SetCursor(textures[index],Hotspot(index),CursorMode.Auto);applied=index;
        }

        public static void RestoreSystemCursor()
        {
            if(applied<0)return;
            Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);applied=-1;panFrame=-1;
        }

        public static void Shutdown()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update-=RestoreWhileEditorInactive;
#endif
            RestoreSystemCursor();
            Array.Clear(textures,0,textures.Length);
            initialized=false;panFrame=-1;panIndex=0;
        }

#if UNITY_EDITOR
        private static void RestoreWhileEditorInactive()
        {
            if(!Application.isPlaying || UnityEditor.EditorApplication.isPaused || !UiApi.IsCursorConfinementActive)
                RestoreSystemCursor();
        }
#endif
    }
}
