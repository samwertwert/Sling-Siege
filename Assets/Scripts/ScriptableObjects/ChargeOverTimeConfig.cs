using System;
using UnityEngine;

namespace SlingSiege.ScriptableObjects
{
    public enum Faction
    {
        Player,
        Enemy,
        Both
    }

    public enum ChargeActorType
    {
        Castle,
        Troop,
        Village
    }

    [Serializable]
    public struct ChargeProfile
    {
        [Header("Start / Limits")]
        public float startValue;
        public float minValue;
        public float maxValue;

        [Header("Rates (per second)")]
        public float accumulateRate;
        public float idleDecayRate;
        public float collisionDecayRate;
        public float movingDecayRate;

        [Header("Sling / Spawn")]
        [Tooltip("How much charge is consumed when spawning/slinging. Final amount = request * slingCostMultiplier.")]
        public float slingCostMultiplier;
        public float slingMinValue;
    }

    /// <summary>
    /// Scriptable definition describing how charge behaves over time for each actor type.
    /// </summary>
    [CreateAssetMenu(menuName = "Sling Siege/Charge Over Time Config", fileName = "ChargeOverTimeConfig")]
    public class ChargeOverTimeConfig : ScriptableObject
    {
        [Header("Player Side")]
        public ChargeProfile playerCastle = new()
        {
            startValue = 10,
            minValue = 0,
            maxValue = 200,
            accumulateRate = 2f,
            idleDecayRate = 0f,
            collisionDecayRate = 0f,
            movingDecayRate = 0f,
            slingCostMultiplier = 1f,
            slingMinValue = 1f
        };

        public ChargeProfile playerTroop = new()
        {
            startValue = 10,
            minValue = 0,
            maxValue = 100,
            accumulateRate = 0f,
            idleDecayRate = 1f,
            collisionDecayRate = 5f,
            movingDecayRate = 0f,
            slingCostMultiplier = 1f,
            slingMinValue = 1f
        };

        [Header("Enemy Side")]
        public ChargeProfile enemyCastle = new()
        {
            startValue = 10,
            minValue = 0,
            maxValue = 200,
            accumulateRate = 2f,
            idleDecayRate = 0f,
            collisionDecayRate = 0f,
            movingDecayRate = 0f,
            slingCostMultiplier = 1f,
            slingMinValue = 1f
        };

        public ChargeProfile enemyTroop = new()
        {
            startValue = 10,
            minValue = 0,
            maxValue = 100,
            accumulateRate = 0f,
            idleDecayRate = 1f,
            collisionDecayRate = 5f,
            movingDecayRate = 0f,
            slingCostMultiplier = 1f,
            slingMinValue = 1f
        };

        [Header("Shared")]
        [Tooltip("Multiplier applied to decay when inside a village. Use 0 to stop decay completely.")]
        public float villageDecayMultiplier = 0f;
    }

    /// <summary>
    /// Runtime helper that consumes a ChargeProfile to mutate charge over time and enforce ownership/layer rules.
    /// </summary>
    [Serializable]
    public class ChargePool
    {
        public float CurrentValue { get; private set; }
        public Faction CurrentFaction { get; private set; }
        public ChargeActorType ActorType { get; private set; }

        private ChargeProfile profile;

        public void Initialize(ChargeProfile profile, Faction faction, ChargeActorType actorType)
        {
            this.profile = profile;
            CurrentFaction = faction;
            ActorType = actorType;
            CurrentValue = Mathf.Clamp(profile.startValue, profile.minValue, profile.maxValue);
        }

        public void Tick(float deltaTime, bool isMoving, bool inVillage, float villageDecayMultiplier)
        {
            float delta = profile.accumulateRate * deltaTime;

            if (profile.idleDecayRate > 0f && !isMoving)
            {
                float decay = profile.idleDecayRate * deltaTime;
                decay *= inVillage ? villageDecayMultiplier : 1f;
                delta -= decay;
            }

            if (profile.movingDecayRate > 0f && isMoving)
            {
                float decay = profile.movingDecayRate * deltaTime;
                decay *= inVillage ? villageDecayMultiplier : 1f;
                delta -= decay;
            }

            CurrentValue = Mathf.Clamp(CurrentValue + delta, profile.minValue, profile.maxValue);
        }

        public void ApplyCollision(float deltaTime, Faction otherFaction, float villageDecayMultiplier)
        {
            CurrentFaction = otherFaction == CurrentFaction ? CurrentFaction : Faction.Both;

            if (profile.collisionDecayRate <= 0f) return;

            float decay = profile.collisionDecayRate * deltaTime;
            decay *= villageDecayMultiplier;
            CurrentValue = Mathf.Clamp(CurrentValue - decay, profile.minValue, profile.maxValue);
        }

        /// <summary>
        /// Consume charge when spawning/slinging. Returns the amount that should be applied to spawned troops.
        /// </summary>
        public float ConsumeForSling(float requestAmount)
        {
            if (CurrentValue <= profile.minValue) return 0f;
            float needed = Mathf.Max(requestAmount, profile.slingMinValue);
            float cost = needed * profile.slingCostMultiplier;

            float available = Mathf.Min(CurrentValue, cost);
            CurrentValue -= available;
            return available / Mathf.Max(profile.slingCostMultiplier, 0.0001f);
        }

        public void SetFaction(Faction faction)
        {
            CurrentFaction = faction;
        }
    }
}

