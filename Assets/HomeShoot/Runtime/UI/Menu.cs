// HomeShoot — menu simple navigable au joystick / aux flèches, affiché dans le FloatingPanel.
//   haut/bas : choisir    gauche/droite : changer une valeur    A/Entrée : valider    B : retour
using System;
using System.Collections.Generic;
using System.Text;
using HomeShoot.Player;

namespace HomeShoot.UI
{
    public sealed class MenuItem
    {
        public string Label;
        /// <summary>Valeur affichée à droite (null = action simple).</summary>
        public Func<string> Value;
        public Action OnSelect;
        /// <summary>Changement de valeur (-1 / +1). Si défini, A fait aussi +1.</summary>
        public Action<int> OnChange;
        public Func<bool> Enabled;

        public static MenuItem Action(string label, Action onSelect) => new MenuItem { Label = label, OnSelect = onSelect };

        public static MenuItem Option(string label, Func<string> value, Action<int> onChange) =>
            new MenuItem { Label = label, Value = value, OnChange = onChange };

        public bool IsEnabled => Enabled == null || Enabled();
    }

    public sealed class Menu
    {
        public readonly List<MenuItem> Items = new List<MenuItem>();
        public Action OnBack;
        public int Selected;

        public Menu Add(MenuItem item) { Items.Add(item); return this; }

        /// <summary>Traite les commandes ; renvoie true si l'affichage doit être rafraîchi.</summary>
        public bool Handle(PlayerButtons b)
        {
            if (Items.Count == 0) return false;
            if (b.NavY != 0)
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    Selected = (Selected - b.NavY + Items.Count) % Items.Count;
                    if (Items[Selected].IsEnabled) break;
                }
                return true;
            }
            var item = Items[Selected];
            if (!item.IsEnabled) return false;
            if (b.NavX != 0 && item.OnChange != null) { item.OnChange(b.NavX); return true; }
            if (b.Confirm)
            {
                if (item.OnChange != null) item.OnChange(1);
                else item.OnSelect?.Invoke();
                return true;
            }
            if (b.Back && OnBack != null) { OnBack(); return true; }
            return false;
        }

        public string Render()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                string value = it.Value != null ? $"  <color=#9FE8FF>< {it.Value()} ></color>" : "";
                string label = it.IsEnabled ? it.Label : $"<color=#777777>{it.Label}</color>";
                sb.AppendLine(i == Selected ? $"<color=#FFD24A>> {label}</color>{value}" : $"   {label}{value}");
            }
            return sb.ToString();
        }
    }
}
