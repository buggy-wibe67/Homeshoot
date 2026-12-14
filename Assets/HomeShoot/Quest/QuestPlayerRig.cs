// HomeShoot — joueur réel : OVRCameraRig (tête, manettes) + OVRInput (boutons) + vibrations.
// API : OVRCameraRig.centerEyeAnchor / rightControllerAnchor / leftControllerAnchor ;
// OVRInput.Get(Axis1D/Axis2D, Controller), GetDown(Button, Controller), SetControllerVibration(freq, amp, Controller).
// Correspondance : gâchette de la main dominante = tirer ; A = valider ; B = retour ; X / Y ; bouton Menu (☰)
// de la manette gauche = pause ; joysticks = navigation ; clic du joystick gauche = HUD de performances.
// À VÉRIFIER SUR CASQUE : sensations des seuils et de la répétition de navigation, vibrations.
#if HOMESHOOT_META
using System.Collections;
using HomeShoot.Core;
using HomeShoot.Player;
using UnityEngine;

namespace HomeShoot.Quest
{
    public sealed class QuestPlayerRig : MonoBehaviour, IPlayerRig
    {
        OVRCameraRig _rig;
        Transform _aimOffset;
        Transform _offHand;
        bool _fireWasHeld;
        int _lastNavY, _lastNavX;
        float _navRepeatAt;
        Coroutine _haptic;

        const float TriggerThreshold = 0.55f;
        const float StickThreshold = 0.6f;

        public static QuestPlayerRig Create(OVRCameraRig rig)
        {
            var q = rig.gameObject.AddComponent<QuestPlayerRig>();
            q._rig = rig;
            // Point de visée : légèrement en avant et incliné vers le bas par rapport à la manette (prise « pistolet »).
            q._aimOffset = new GameObject("HomeShoot AimPoint").transform;
            q._offHand = new GameObject("HomeShoot OffHandPoint").transform;
            q.ApplyHandedness();
            return q;
        }

        /// <summary>(Re)place l'arme sur la main dominante choisie dans les options.</summary>
        public void ApplyHandedness()
        {
            bool left = GameSettings.LeftHanded;
            _aimOffset.SetParent(left ? _rig.leftControllerAnchor : _rig.rightControllerAnchor, false);
            _aimOffset.localPosition = new Vector3(0f, -0.01f, 0.04f);
            _aimOffset.localRotation = Quaternion.Euler(30f, 0f, 0f);
            _offHand.SetParent(left ? _rig.rightControllerAnchor : _rig.leftControllerAnchor, false);
            _offHand.localPosition = new Vector3(0f, 0.03f, 0f);
            _offHand.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            HomeShootLog.Info("Input", "Main dominante : " + (left ? "gauche" : "droite"));
        }

        OVRInput.Controller Dominant => GameSettings.LeftHanded ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;

        public Transform Head => _rig.centerEyeAnchor;
        public Transform AimHand => _aimOffset;
        public Transform OffHand => _offHand;
        public bool IsReady => _rig != null && _rig.centerEyeAnchor != null;

        public PlayerButtons Read()
        {
            float trig = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, Dominant);
            bool held = trig > TriggerThreshold;
            var b = new PlayerButtons
            {
                FireHeld = held,
                FireDown = held && !_fireWasHeld,
                Confirm = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch),
                Back = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch),
                AltX = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch),   // X
                AltY = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.LTouch),   // Y
                Menu = OVRInput.GetDown(OVRInput.Button.Start, OVRInput.Controller.LTouch),
                ToggleHud = OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch),
            };
            _fireWasHeld = held;

            var stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch)
                      + OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
            stick = Vector2.ClampMagnitude(stick, 1f);
            b.Stick = stick;
            int ny = stick.y > StickThreshold ? 1 : stick.y < -StickThreshold ? -1 : 0;
            int nx = stick.x > StickThreshold ? 1 : stick.x < -StickThreshold ? -1 : 0;
            float now = Time.unscaledTime;
            if (ny != _lastNavY || nx != _lastNavX) { _navRepeatAt = now + 0.45f; b.NavY = ny; b.NavX = nx; }
            else if ((ny != 0 || nx != 0) && now >= _navRepeatAt) { _navRepeatAt = now + 0.18f; b.NavY = ny; b.NavX = nx; }
            _lastNavY = ny; _lastNavX = nx;
            return b;
        }

        public void Haptic(float amplitude, float seconds)
        {
            if (!GameSettings.Haptics) return;
            if (_haptic != null) StopCoroutine(_haptic);
            _haptic = StartCoroutine(HapticRoutine(Dominant, Mathf.Clamp01(amplitude), seconds));
        }

        static IEnumerator HapticRoutine(OVRInput.Controller c, float amp, float seconds)
        {
            OVRInput.SetControllerVibration(1f, amp, c);
            yield return new WaitForSecondsRealtime(Mathf.Min(seconds, 1.5f));
            OVRInput.SetControllerVibration(0f, 0f, c);
        }

        void OnDisable()
        {
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.LTouch);
        }

        public string Label(PlayerButton b)
        {
            switch (b)
            {
                case PlayerButton.Fire: return "gâchette";
                case PlayerButton.Confirm: return "A";
                case PlayerButton.Back: return "B";
                case PlayerButton.AltX: return "X";
                case PlayerButton.AltY: return "Y";
                case PlayerButton.Menu: return "Menu";
                default: return b.ToString();
            }
        }
    }
}
#endif
