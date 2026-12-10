// HomeShoot — joueur simulé au clavier et à la souris, pour jouer dans l'éditeur sans casque.
//   ZQSD/WASD : marcher      clic droit maintenu + souris : regarder      C : s'accroupir
//   clic gauche : tirer      Entrée/Espace : A (valider)      Retour arrière : B
//   X / Y : boutons X / Y    Échap ou Tab : menu/pause         flèches : naviguer      F1 : HUD
// Les déplacements sont limités par un filtre fourni par le jeu (zone praticable), comme le serait un joueur
// prudent qui ne traverse pas les meubles.
using System;
using UnityEngine;

namespace HomeShoot.Player
{
    public sealed class SimulatedPlayerRig : MonoBehaviour, IPlayerRig
    {
        public float eyeHeight = 1.6f;
        public float crouchHeight = 1.0f;
        public float walkSpeed = 1.4f;
        public float lookSensitivity = 0.12f;

        /// <summary>Filtre de déplacement : (position actuelle, position voulue) -> position autorisée.</summary>
        public Func<Vector3, Vector3, Vector3> MoveFilter;

        Transform _head;
        Transform _aim;
        Transform _off;
        float _yaw;
        float _pitch;
        float _currentEye;
        float _floorY;

        public Transform Head => _head;
        public Transform AimHand => _aim;
        public Transform OffHand => _off;
        public bool IsReady => _head != null;

        public static SimulatedPlayerRig Create(Transform parent)
        {
            var go = new GameObject("SimulatedPlayer");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<SimulatedPlayerRig>();
            rig.Build();
            return rig;
        }

        void Build()
        {
            var headGo = new GameObject("Head (Camera)");
            headGo.tag = "MainCamera";
            headGo.transform.SetParent(transform, false);
            var cam = headGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 75f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            headGo.AddComponent<AudioListener>();
            _head = headGo.transform;

            _aim = new GameObject("AimHand").transform;
            _aim.SetParent(_head, false);
            _aim.localPosition = new Vector3(0.18f, -0.22f, 0.32f);
            // l'arme vise le centre de l'écran à 3 m : le tir part de la « main » mais touche ce qu'on regarde
            _aim.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, 3f) - _aim.localPosition, Vector3.up);

            _off = new GameObject("OffHand").transform;
            _off.SetParent(_head, false);
            _off.localPosition = new Vector3(-0.2f, -0.2f, 0.4f);
            _off.localRotation = Quaternion.Euler(-35f, 25f, 0f);

            _currentEye = eyeHeight;
        }

        /// <summary>Place le joueur debout à une position du sol, regard selon le lacet donné.</summary>
        public void Teleport(Vector3 floorPosition, float yawDegrees)
        {
            _floorY = floorPosition.y;
            transform.position = floorPosition;
            _yaw = yawDegrees;
            _pitch = 0f;
            ApplyPose();
        }

        void Update()
        {
            if (_head == null) return;
            float dt = Time.unscaledDeltaTime;

            if (SimKeys.MouseRightHeld)
            {
                var d = SimKeys.MouseDelta * lookSensitivity;
                _yaw += d.x;
                _pitch = Mathf.Clamp(_pitch - d.y, -80f, 80f);
            }

            // On ne marche que si le jeu n'est pas figé (pause de sécurité) : timeScale 0 => pas de déplacement.
            if (Time.timeScale > 0f)
            {
                var input = Vector2.zero;
                if (SimKeys.Held(SimKey.W)) input.y += 1;
                if (SimKeys.Held(SimKey.S)) input.y -= 1;
                if (SimKeys.Held(SimKey.D)) input.x += 1;
                if (SimKeys.Held(SimKey.A) || SimKeys.Held(SimKey.Q)) input.x -= 1;
                if (input.sqrMagnitude > 0)
                {
                    var rot = Quaternion.Euler(0, _yaw, 0);
                    var move = rot * new Vector3(input.x, 0, input.y).normalized * walkSpeed * dt;
                    var target = transform.position + move;
                    transform.position = MoveFilter != null ? MoveFilter(transform.position, target) : target;
                }
            }

            float wantEye = SimKeys.Held(SimKey.C) ? crouchHeight : eyeHeight;
            _currentEye = Mathf.MoveTowards(_currentEye, wantEye, dt * 2.5f);
            ApplyPose();
        }

        void ApplyPose()
        {
            var p = transform.position;
            transform.position = new Vector3(p.x, _floorY, p.z);
            _head.localPosition = new Vector3(0, _currentEye, 0);
            _head.rotation = Quaternion.Euler(_pitch, _yaw, 0);
            // L'arme vise ce qui est au centre de l'écran : le premier obstacle touché par le regard, sinon un point
            // à 8 m. Une convergence fixe à 8 m décalait le tir de ~20 cm à 1-2 m (la main est en bas à droite) :
            // une cible proche sous le réticule n'était jamais touchée en simulation.
            float aimDistance = 8f;
            if (Physics.Raycast(new Ray(_head.position, _head.forward), out var look, 8f, ~0, QueryTriggerInteraction.Ignore)
                && look.distance > 0.3f)
                aimDistance = look.distance;
            var target = _head.position + _head.forward * aimDistance;
            _aim.rotation = Quaternion.LookRotation(target - _aim.position, _head.up);
        }

        public PlayerButtons Read()
        {
            var b = new PlayerButtons
            {
                FireHeld = SimKeys.MouseLeftHeld,
                FireDown = SimKeys.MouseLeftDown,
                Confirm = SimKeys.Down(SimKey.Enter) || SimKeys.Down(SimKey.Space),
                Back = SimKeys.Down(SimKey.Backspace),
                AltX = SimKeys.Down(SimKey.X),
                AltY = SimKeys.Down(SimKey.Y),
                Menu = SimKeys.Down(SimKey.Escape) || SimKeys.Down(SimKey.Tab),
                ToggleHud = SimKeys.Down(SimKey.F1),
            };
            if (SimKeys.Down(SimKey.Up)) b.NavY = 1;
            else if (SimKeys.Down(SimKey.Down)) b.NavY = -1;
            if (SimKeys.Down(SimKey.Right)) b.NavX = 1;
            else if (SimKeys.Down(SimKey.Left)) b.NavX = -1;
            b.Stick = new Vector2(
                (SimKeys.Held(SimKey.Right) ? 1 : 0) - (SimKeys.Held(SimKey.Left) ? 1 : 0),
                (SimKeys.Held(SimKey.Up) ? 1 : 0) - (SimKeys.Held(SimKey.Down) ? 1 : 0));
            return b;
        }

        public void Haptic(float amplitude, float seconds) { /* pas de vibration au clavier */ }

        public void ApplyHandedness() { /* l'arme suit la souris : pas de main dominante */ }

        public string Label(PlayerButton b)
        {
            switch (b)
            {
                case PlayerButton.Fire: return "clic gauche";
                case PlayerButton.Confirm: return "Entrée";
                case PlayerButton.Back: return "Retour arr.";
                case PlayerButton.AltX: return "X";
                case PlayerButton.AltY: return "Y";
                case PlayerButton.Menu: return "Échap";
                default: return b.ToString();
            }
        }
    }
}
