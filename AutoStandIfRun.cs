using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace AutoStandIfRun;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class AutoStandIfRun : BaseUnityPlugin
{
    internal const string PluginGuid = "TactiKot.AutoStandIfRun";
    internal const string PluginName = "AutoStandIfRun";
    internal const string PluginVersion = "0.3.0";

    private ConfigEntry<bool> _enabled = null!;
    private ConfigEntry<KeyCode> _runKey = null!;
    private PlayerController? _playerControllerCache;
    private PlayerController? _controllerAwaitingCrouchRestore;
    private bool _hasLoggedMultipleControllersWarning;

    private void Awake()
    {
        _enabled = Config.Bind("General", "Enabled", true, "Enable automatic stand-up while holding the run key.");
        _runKey = Config.Bind("Input", "RunKey", KeyCode.LeftShift, "Key that temporarily releases crouch while held.");

        // Prevent the plugin from being deleted
        gameObject.transform.parent = null;
        gameObject.hideFlags = HideFlags.HideAndDontSave;

        Logger.LogInfo($"{PluginGuid} v{PluginVersion} has loaded.");
    }

    private void OnDestroy()
    {
        _playerControllerCache = null;
        _controllerAwaitingCrouchRestore = null;
    }

    private void Update()
    {
        if (!_enabled.Value) return;

        if (Input.GetKeyDown(_runKey.Value))
        {
            HandleRunPressed();
        }

        if (Input.GetKeyUp(_runKey.Value))
        {
            HandleRunReleased();
        }
    }

    private void HandleRunPressed()
    {
        _controllerAwaitingCrouchRestore = null;

        if (!TryGetPlayerController(out var playerController)) return;
        if (playerController is not { toggleCrouch: true, Sliding: false }) return;

        // While run is held we request standing up. If something overhead blocks that
        // immediately, the game may keep the player crouched until there is room.
        // Releasing run while still crouched must restore toggleCrouch so the player
        // does not stand up later after leaving cover.
        _controllerAwaitingCrouchRestore = playerController;
        playerController.toggleCrouch = false;
    }

    private void HandleRunReleased()
    {
        var playerController = _controllerAwaitingCrouchRestore;
        _controllerAwaitingCrouchRestore = null;

        if (!playerController || !playerController.isActiveAndEnabled || !playerController.Crouching) return;

        playerController.toggleCrouch = true;
    }

    private bool TryGetPlayerController(out PlayerController? playerController)
    {
        if (_playerControllerCache && _playerControllerCache.isActiveAndEnabled)
        {
            playerController = _playerControllerCache;
            return true;
        }

        _playerControllerCache = null;

        PlayerController? firstActiveController = null;
        var activeControllerCount = 0;

        foreach (var candidate in FindObjectsOfType<PlayerController>())
        {
            if (!candidate || !candidate.isActiveAndEnabled) continue;

            activeControllerCount++;
            firstActiveController ??= candidate;
        }

        if (activeControllerCount > 1 && !_hasLoggedMultipleControllersWarning)
        {
            _hasLoggedMultipleControllersWarning = true;
            Logger.LogWarning($"Found {activeControllerCount} active PlayerController instances. Using the first active instance.");
        }

        _playerControllerCache = firstActiveController;
        playerController = _playerControllerCache;
        return playerController;
    }
}
