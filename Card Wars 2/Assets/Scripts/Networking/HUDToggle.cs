using System;
using System.Collections;
using System.Collections.Generic;
using Mirror;
using Mirror.Discovery;
using Unity.VisualScripting;
using UnityEngine;

public class HUDToggle : MonoBehaviour
{
    private NetworkDiscoveryHUD hud;
    
    private void Start()
    {
        hud = GetComponent<NetworkDiscoveryHUD>();

        if (hud == null)
        {
            Debug.LogError("No HUD found, can't hide it");
        }
        else
        {
            if (Application.isEditor)       // Unity editor (including ParrelSync clones)
                hud.enabled = true;
            else if (Debug.isDebugBuild) // Standalone build with Development Build ticked
                hud.enabled = true;
            else                            // Release Build
                hud.enabled = false;
        }
    }
}
