using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Systems
{
    /// <summary>
    /// M1 데모: 합성 sprite + UnitAnimator로 인프라 동작 시각 확인.
    /// 자산 파일 없이 런타임 합성. Game 씬에 1개 GameObject로 배치.
    /// 향후 spawn 시스템(M2+) 도입 시 자연스럽게 대체.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(UnitAnimator))]
    public class DemoUnit : MonoBehaviour
    {
        [SerializeField] private int _col = 1;
        [SerializeField] private int _row = 1;

        private void Start()
        {
            var renderer = GetComponent<SpriteRenderer>();
            var animator = GetComponent<UnitAnimator>();

            // 1. Board 셀 위치로 이동
            if (Board.Instance != null)
                transform.position = Board.Instance.CellToWorld(new GridCoord(_col, _row));
            else
                Debug.LogWarning("[DemoUnit] Board.Instance 없음. 위치 설정 건너뜀.");

            // 2. 3프레임 합성 sprite (회색조 펄스)
            var spriteSet = ScriptableObject.CreateInstance<UnitSpriteSet>();
            spriteSet.frames = new[]
            {
                CreateColoredSprite(new Color(1.0f, 1.0f, 1.0f)),  // white
                CreateColoredSprite(new Color(0.7f, 0.7f, 0.7f)),  // light gray
                CreateColoredSprite(new Color(0.4f, 0.4f, 0.4f)),  // dark gray
            };

            // 3. MotionConfig: Idle = 3프레임 loop
            var config = ScriptableObject.CreateInstance<MotionConfig>();
            config.ranges[0] = new MotionRange
            {
                type = MotionType.Idle,
                startFrame = 0,
                frameCount = 3,
                loop = true
            };

            // 4. UnitAnimator 설정 + Idle 재생
            animator.Configure(renderer, config, spriteSet);
            animator.PlayMotion(MotionType.Idle);
        }

        private static Sprite CreateColoredSprite(Color color)
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            // PPU=32 → 32px 스프라이트 = 1 world unit (Board.cellSize=1과 일치)
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit: 32);
        }
    }
}
