using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AutoStandIfRun;

[BepInPlugin("TactiKot.AutoStandIfRun", "AutoStandIfRun", "0.3")]
public class AutoStandIfRun : BaseUnityPlugin
{
    internal static AutoStandIfRun Instance { get; private set; } = null!;
    internal new static ManualLogSource Logger => Instance._logger;
    private ManualLogSource _logger => base.Logger;
    internal Harmony? Harmony { get; set; }
    
    private PlayerController? _playerControllerCache;
    private bool wantToStand = false;

    private void Awake()
    {
        Instance = this;
        
        // Prevent the plugin from being deleted
        this.gameObject.transform.parent = null;
        this.gameObject.hideFlags = HideFlags.HideAndDontSave;

        Patch();

        Logger.LogInfo($"{Info.Metadata.GUID} v{Info.Metadata.Version} has loaded!");
    }

    private void Start()
    {
        wantToStand = false;
    }

    internal void Patch()
    {
        Harmony ??= new Harmony(Info.Metadata.GUID);
        Harmony.PatchAll();
    }

    internal void Unpatch()
    {
        Harmony?.UnpatchSelf();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            if (!_playerControllerCache)
            {
                _playerControllerCache = FindObjectOfType<PlayerController>();
            }

            if (!_playerControllerCache) return;

            if (_playerControllerCache is { toggleCrouch: true, Sliding: false , })
            {
                wantToStand = true;
                _playerControllerCache.toggleCrouch = false;
            }
        }

        if (Input.GetKeyUp(KeyCode.LeftShift))
        {
            if (!_playerControllerCache)
            {
                _playerControllerCache = FindObjectOfType<PlayerController>();
            }
            if (!_playerControllerCache) return;
            if (_playerControllerCache is not { Crouching: true, } || !wantToStand) return;
            wantToStand = false;
            _playerControllerCache.toggleCrouch = true;
        }
    }
}