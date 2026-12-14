// HomeShoot — choix de la plateforme : jamais de simulation de secours silencieuse sur le casque.
using HomeShoot.Core;
using NUnit.Framework;

namespace HomeShoot.Tests
{
    public sealed class PlatformResolveTests
    {
        [Test]
        public void Auto_OnComputer_IsSimulation_WithoutError()
        {
            Assert.AreEqual(PlatformMode.Simulation, PlatformRegistry.Resolve(PlatformMode.Auto, false, true, out var e));
            Assert.IsNull(e);
            Assert.AreEqual(PlatformMode.Simulation, PlatformRegistry.Resolve(PlatformMode.Auto, false, false, out e));
            Assert.IsNull(e);
        }

        [Test]
        public void Auto_OnHeadset_IsQuest()
        {
            Assert.AreEqual(PlatformMode.Quest, PlatformRegistry.Resolve(PlatformMode.Auto, true, true, out var e));
            Assert.IsNull(e);
        }

        [Test]
        public void Auto_OnHeadset_WithoutMetaIntegration_IsAnError_NotASimulation()
        {
            var mode = PlatformRegistry.Resolve(PlatformMode.Auto, true, false, out var e);
            Assert.AreEqual(PlatformMode.Quest, mode, "Pas de bascule en simulation sur le casque");
            Assert.IsNotNull(e, "L'absence d'intégration Quest doit être signalée");
        }

        [Test]
        public void QuestRequested_WithoutMetaIntegration_IsAnError()
        {
            Assert.AreEqual(PlatformMode.Quest, PlatformRegistry.Resolve(PlatformMode.Quest, false, false, out var e));
            Assert.IsNotNull(e);
        }

        [Test]
        public void SimulationRequested_StaysSimulation()
        {
            Assert.AreEqual(PlatformMode.Simulation, PlatformRegistry.Resolve(PlatformMode.Simulation, true, true, out var e));
            Assert.IsNull(e);
        }
    }
}
