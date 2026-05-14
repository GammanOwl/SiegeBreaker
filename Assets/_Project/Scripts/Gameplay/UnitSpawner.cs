using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// Factory for the temporary M1 combat slice.
    /// </summary>
    public static class UnitSpawner
    {
        private const int SpriteSize = 32;
        private const int PixelsPerUnit = 32;

        public static Unit SpawnPlayerUnit(UnitData data, int gradeIndex, GridCoord cell)
        {
            if (data == null)
            {
                Debug.LogError("[UnitSpawner] UnitData is null.");
                return null;
            }

            if (data.gradeStats == null || gradeIndex < 0 || gradeIndex >= data.gradeStats.Length)
            {
                Debug.LogError($"[UnitSpawner] Grade index out of range: {gradeIndex}");
                return null;
            }

            var stats = data.gradeStats[gradeIndex];
            return BuildUnit(
                string.IsNullOrEmpty(data.displayName) ? data.id : data.displayName,
                Faction.Player,
                cell,
                stats.hp,
                stats.attack,
                stats.range,
                stats.attackInterval,
                data.spriteSet,
                PlayerPulse(),
                stats.moveSpeed,
                Color.white);
        }

        public static Unit SpawnEnemyFootman(GridCoord cell, UnitSpriteSet spriteSet = null, Color? tint = null)
        {
            return BuildUnit(
                "Footman",
                Faction.Enemy,
                cell,
                EnemyDefs.Footman.Hp,
                EnemyDefs.Footman.Attack,
                EnemyDefs.Footman.Range,
                EnemyDefs.Footman.AttackIntervalSec,
                spriteSet: spriteSet,
                fallbackColors: EnemyPulse(),
                moveSpeed: EnemyDefs.Footman.MoveSpeed,
                rendererColor: tint ?? Color.white);
        }

        private static Unit BuildUnit(
            string unitName,
            Faction faction,
            GridCoord cell,
            int hp,
            int attack,
            int range,
            float attackIntervalSec,
            UnitSpriteSet spriteSet,
            Color[] fallbackColors,
            float moveSpeed,
            Color rendererColor)
        {
            var go = new GameObject(unitName);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.color = rendererColor;
            var animator = go.AddComponent<UnitAnimator>();
            var unit = go.AddComponent<Unit>();

            var motionConfig = ResolveMotionConfig(spriteSet);
            var resolvedSpriteSet = spriteSet != null ? spriteSet : BuildSpriteSet(fallbackColors);

            animator.Configure(renderer, motionConfig, resolvedSpriteSet);
            animator.PlayMotion(MotionType.Idle);
            animator.SetFacing(faction == Faction.Player);

            if (Board.Instance != null)
            {
                go.transform.position = Board.Instance.CellToWorld(cell);
            }

            unit.Initialize(faction, cell, hp, attack, range, attackIntervalSec, animator, moveSpeed);
            UnitRegistry.Instance?.Register(unit);
            TickManager.Instance?.Register(unit);
            return unit;
        }

        private static MotionConfig ResolveMotionConfig(UnitSpriteSet spriteSet)
        {
            if (spriteSet != null && GameData.Manifest?.motionConfig != null)
            {
                return GameData.Manifest.motionConfig;
            }

            var config = ScriptableObject.CreateInstance<MotionConfig>();
            config.ranges[0] = new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 3, loop = true };
            config.ranges[1] = new MotionRange { type = MotionType.Walk, startFrame = 3, frameCount = 0, loop = true };
            config.ranges[2] = new MotionRange { type = MotionType.Attack, startFrame = 3, frameCount = 3, loop = false };
            config.ranges[3] = new MotionRange { type = MotionType.Hit, startFrame = 6, frameCount = 0, loop = false };
            config.ranges[4] = new MotionRange { type = MotionType.Die, startFrame = 6, frameCount = 3, loop = false };
            return config;
        }

        private static UnitSpriteSet BuildSpriteSet(Color[] pulseColors)
        {
            var spriteSet = ScriptableObject.CreateInstance<UnitSpriteSet>();
            spriteSet.frames = new Sprite[9];

            spriteSet.frames[0] = CreateColoredSprite(pulseColors[0]);
            spriteSet.frames[1] = CreateColoredSprite(pulseColors[1]);
            spriteSet.frames[2] = CreateColoredSprite(pulseColors[2]);

            var flash = new Color(1.0f, 1.0f, 0.7f, 1.0f);
            spriteSet.frames[3] = CreateColoredSprite(flash);
            spriteSet.frames[4] = CreateColoredSprite(pulseColors[0]);
            spriteSet.frames[5] = CreateColoredSprite(flash);

            spriteSet.frames[6] = CreateColoredSprite(pulseColors[2]);
            spriteSet.frames[7] = CreateColoredSprite(new Color(0.3f, 0.3f, 0.3f, 1.0f));
            spriteSet.frames[8] = CreateColoredSprite(new Color(0.1f, 0.1f, 0.1f, 0.5f));
            return spriteSet;
        }

        private static Sprite CreateColoredSprite(Color color)
        {
            var texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false);
            var pixels = new Color[SpriteSize * SpriteSize];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }

        private static Color[] PlayerPulse()
        {
            return new[]
            {
                new Color(1.0f, 1.0f, 1.0f, 1.0f),
                new Color(0.7f, 0.7f, 0.7f, 1.0f),
                new Color(0.4f, 0.4f, 0.4f, 1.0f)
            };
        }

        private static Color[] EnemyPulse()
        {
            return new[]
            {
                new Color(1.0f, 0.4f, 0.4f, 1.0f),
                new Color(0.9f, 0.2f, 0.2f, 1.0f),
                new Color(0.7f, 0.1f, 0.1f, 1.0f)
            };
        }
    }
}
