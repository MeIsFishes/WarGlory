using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using BbxCommon;

namespace BbxCommon
{
    [DisableAutoCreation]
    public partial class InputSystem : EcsMixSystemBase
    {
        protected override void OnSystemUpdate()
        {
            SimplePool.Alloc(out Dictionary<int, bool> keyStates);
            InputApi.GetKeyStateRequestDic(keyStates);
            SimplePool.Alloc(out List<int> pressedKeys);
            foreach (var pair in keyStates)
            {
                if (Input.GetKey((KeyCode)pair.Key))
                {
                    pressedKeys.Add(pair.Key);
                }
            }
            for (int i = 0; i < pressedKeys.Count; i++)
            {
                keyStates[pressedKeys[i]] = true;
            }
            pressedKeys.CollectToPool();
            InputApi.Tick(keyStates);
            keyStates.CollectToPool();
        }
    }
}
