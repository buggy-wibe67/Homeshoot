// HomeShoot — tests des scénarios de la source simulée (permission refusée, aucune donnée, configuration).
using System.Threading.Tasks;
using HomeShoot.Room;
using HomeShoot.UI;
using HomeShoot.Player;
using NUnit.Framework;

namespace HomeShoot.Tests
{
    public class SimulatedSourceTests
    {
        static SimulatedRoomSource Source(SimulationScenario s) => new SimulatedRoomSource(SimulatedRoomPreset.LivingRoom, s) { LoadDelayMs = 0 };

        static RoomLoadResult Load(SimulatedRoomSource src) => Task.Run(() => src.LoadAsync()).GetAwaiter().GetResult();

        [Test]
        public void PermissionDeniedScenario()
        {
            var src = Source(SimulationScenario.PermissionDenied);
            bool granted = true;
            src.RequestPermission(g => granted = g);
            Assert.IsFalse(granted);
            Assert.AreEqual(RoomLoadStatus.PermissionDenied, Load(src).Status);
        }

        [Test]
        public void NoDataThenSpaceSetupScenario()
        {
            var src = Source(SimulationScenario.NoRoomData);
            src.RequestPermission(_ => { });
            Assert.AreEqual(RoomLoadStatus.NoRoomData, Load(src).Status);
            Assert.IsTrue(Task.Run(() => src.RequestSpaceSetupAsync()).GetAwaiter().GetResult());
            var r = Load(src);
            Assert.AreEqual(RoomLoadStatus.Success, r.Status);
            Assert.IsTrue(r.Room.HasFloor);
        }

        [Test]
        public void RoomLostEventIsRaised()
        {
            var src = Source(SimulationScenario.RoomAvailable);
            bool lost = false;
            src.RoomLost += () => lost = true;
            src.SimulateRoomLost();
            Assert.IsTrue(lost);
        }
    }

    public class MenuTests
    {
        [Test]
        public void NavigationSkipsDisabledItemsAndWraps()
        {
            int selected = -1;
            var m = new Menu();
            m.Add(MenuItem.Action("a", () => selected = 0));
            m.Add(new MenuItem { Label = "b", Enabled = () => false });
            m.Add(MenuItem.Action("c", () => selected = 2));
            m.Handle(new PlayerButtons { NavY = -1 });
            Assert.AreEqual(2, m.Selected, "l'entrée désactivée est sautée");
            m.Handle(new PlayerButtons { Confirm = true });
            Assert.AreEqual(2, selected);
            m.Handle(new PlayerButtons { NavY = -1 });
            Assert.AreEqual(0, m.Selected, "retour au début");
        }

        [Test]
        public void OptionChangesWithLeftRight()
        {
            int v = 0;
            var m = new Menu();
            m.Add(MenuItem.Option("v", () => v.ToString(), d => v += d));
            m.Handle(new PlayerButtons { NavX = 1 });
            m.Handle(new PlayerButtons { NavX = 1 });
            m.Handle(new PlayerButtons { NavX = -1 });
            Assert.AreEqual(1, v);
        }
    }
}
