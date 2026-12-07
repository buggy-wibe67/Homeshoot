// HomeShoot — partie (version provisoire de la PR 2 : le jeu de tir arrive dans la PR 3).
using HomeShoot.Core;
using HomeShoot.Player;
using HomeShoot.UI;

namespace HomeShoot.Game
{
    public sealed partial class GameFlow
    {
        void InitPlay() { }

        void BuildMainMenu()
        {
            var m = new Menu();
            m.Add(new MenuItem { Label = "Jouer (PR 3)", Enabled = () => false });
            m.Add(MenuItem.Action("Modifier la zone de jeu", () => Go(FlowState.PlayAreaSetup)));
            m.Add(MenuItem.Action("Recharger / changer de pièce", () => Go(FlowState.Loading)));
            m.Add(MenuItem.Action("Arène manuelle", () => Go(FlowState.ArenaSetup)));
            m.Add(MenuItem.Action("Options", () => Go(FlowState.Options)));
            m.Selected = 1;
            ShowMenu("Home Shoot", _room != null ? _room.Name : "", m);
        }

        void OnEnterPlayState(FlowState s, FlowState prev) { }
        void UpdatePlay(PlayerButtons b) { }
        void RefreshPlay() { }
    }
}
