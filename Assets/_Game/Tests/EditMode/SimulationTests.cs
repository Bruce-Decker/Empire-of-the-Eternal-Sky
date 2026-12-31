using System;
using System.Collections.Generic;
using EternalSky.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace EternalSky.Tests
{
    public sealed class SimulationTests
    {
        [Test]
        public void Bounds_ClampMovesOutsidePositionToEdgeAndKeepsHeight()
        {
            var bounds = new MapBounds(new Vector2(500f, 300f));

            Assert.That(bounds.Clamp(new Vector3(999f, 7f, -999f)), Is.EqualTo(new Vector3(250f, 7f, -150f)));
            Assert.That(bounds.Contains(new Vector3(250f, 0f, 150f)), Is.True);
            Assert.That(bounds.Contains(new Vector3(0f, 0f, 151f)), Is.False);
        }

        [TestCase(1, 10)]
        [TestCase(50, 10)]
        [TestCase(53, 10)]
        [TestCase(2000, 50)]
        public void Formation_SlotsNeverOverlapAndRanksAreCentred(int soldierCount, int files)
        {
            const float spacing = 2f;
            var slots = new HashSet<Vector2Int>();
            float sumX = 0f;

            for (int i = 0; i < soldierCount; i++)
            {
                Vector3 slot = FormationLayout.GetBlockSlot(i, soldierCount, files, spacing);
                sumX += slot.x;
                Assert.That(slots.Add(Vector2Int.RoundToInt(new Vector2(slot.x, slot.z) * 100f)), Is.True, $"Slot {i} overlaps");
            }

            Assert.That(sumX / soldierCount, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void Formation_FirstSlotIsInFrontRank()
        {
            float front = FormationLayout.GetBlockSlot(0, 50, 10, 2f).z;
            float rear = FormationLayout.GetBlockSlot(49, 50, 10, 2f).z;
            Assert.That(front, Is.EqualTo(4f));
            Assert.That(rear, Is.EqualTo(-4f));
        }

        [Test]
        public void Formation_RejectsInvalidInput()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FormationLayout.GetBlockSlot(0, 10, 0, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => FormationLayout.GetBlockSlot(10, 10, 5, 2f));
        }

        [Test]
        public void Simulation_AssignsUniqueIdsGrowsAndClampsToMap()
        {
            var simulation = new BattlefieldSimulation(new MapBounds(new Vector2(100f, 100f)), initialCapacity: 2);
            var ids = new HashSet<int>();

            for (int i = 0; i < 100; i++)
            {
                Assert.That(ids.Add(simulation.AddSoldier(new SoldierState { Position = new Vector3(i, 0f, 0f) })), Is.True);
            }

            Assert.That(simulation.SoldierCount, Is.EqualTo(100));
            Assert.That(simulation.Soldiers[99].Position.x, Is.EqualTo(50f));
        }
    }
}
