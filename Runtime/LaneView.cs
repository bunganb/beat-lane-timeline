using System.Collections.Generic;
using UnityEngine;

namespace BeatLane
{
    [DisallowMultipleComponent]
    public sealed class LaneView : MonoBehaviour
    {
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform hitPoint;
        [SerializeField] private Collider2D inputArea;
        [Tooltip("Optional scene art. Assign your sprite on this Sprite Renderer.")]
        [SerializeField] private SpriteRenderer laneArt;
        [Tooltip("Optional scene art. Assign your sprite on this Sprite Renderer.")]
        [SerializeField] private SpriteRenderer targetArt;
        [SerializeField, Min(0.01f)] private float noteWidth = 0.72f;
        [SerializeField] private GameObject pressEffect;
        [SerializeField, Min(0.01f)] private float pressEffectSeconds = 0.3f;

        private sealed class NoteArt
        {
            public SpriteRenderer Head, Body, Tail;
        }

        private sealed class Effect
        {
            public GameObject Instance;
            public GameObject Prefab;
            public double ExpiresAt;
        }

        private readonly List<NoteArt> notes = new List<NoteArt>();
        private readonly List<Effect> activeEffects = new List<Effect>();
        private readonly Dictionary<GameObject, Stack<Effect>> freeEffects = new Dictionary<GameObject, Stack<Effect>>();
        private Transform runtimeRoot;
        private int visibleNotes;
        private static Sprite fallback;
        private Vector3 Hit => hitPoint ? hitPoint.position : transform.position;
        private Vector3 Spawn => spawnPoint ? spawnPoint.position : Hit + transform.up * 4;

        public bool IsConfigured => spawnPoint && hitPoint;

        internal bool Contains(Camera camera, Vector2 position)
        {
            if (!camera || !inputArea || !inputArea.isActiveAndEnabled)
                return false;
            var plane = new Plane(Vector3.forward, inputArea.transform.position);
            var ray = camera.ScreenPointToRay(position);
            return plane.Raycast(ray, out float distance) && inputArea.OverlapPoint(ray.GetPoint(distance));
        }

        internal void BeginFrame() => visibleNotes = 0;

        internal void DrawNote(NoteKind kind, NoteDefinition definition, Color color, float headProgress, float tailProgress)
        {
            if (visibleNotes == notes.Count)
                notes.Add(new NoteArt { Head = MakeRenderer("Head", 2), Body = MakeRenderer("Body", 1), Tail = MakeRenderer("Tail", 2) });
            var art = notes[visibleNotes++];
            float width = Mathf.Max(0.01f, noteWidth);
            Vector3 head = transform.InverseTransformPoint(Vector3.Lerp(Hit, Spawn, headProgress));
            Vector3 tail = transform.InverseTransformPoint(Vector3.Lerp(Hit, Spawn, tailProgress));
            bool hold = kind == NoteKind.Hold;
            Sprite headSprite = definition ? (hold ? definition.holdHead : definition.tapSprite) : null;
            Sprite bodySprite = definition ? definition.holdBody : null;
            Sprite tailSprite = definition ? definition.holdTail : null;
            DrawPart(art.Head, headSprite, color, head, width, HeightFor(headSprite, width), 0);
            var delta = tail - head;
            bool showTail = hold && delta.sqrMagnitude > 0.0001f;
            art.Body.enabled = art.Tail.enabled = showTail;
            if (showTail)
            {
                float angle = Mathf.Atan2(-delta.x, delta.y) * Mathf.Rad2Deg;
                DrawPart(art.Body, bodySprite, color, (tail + head) * 0.5f, width * 0.55f, delta.magnitude, angle);
                DrawPart(art.Tail, tailSprite, color, tail, width, HeightFor(tailSprite, width), 0);
            }
        }

        internal void EndFrame()
        {
            for (int i = visibleNotes; i < notes.Count; i++)
                notes[i].Head.enabled = notes[i].Body.enabled = notes[i].Tail.enabled = false;
        }

        internal void Flash() => PlayEffect(pressEffect, pressEffectSeconds);

        internal GameObject PlayEffect(GameObject prefab, float seconds, bool loop = false)
        {
            if (!prefab || !isActiveAndEnabled)
                return null;
            if (!freeEffects.TryGetValue(prefab, out var pool))
                freeEffects.Add(prefab, pool = new Stack<Effect>());

            Effect effect = null;
            while (pool.Count > 0 && (effect == null || !effect.Instance))
                effect = pool.Pop();
            if (effect == null || !effect.Instance)
            {
                var instance = Instantiate(prefab, Hit, prefab.transform.rotation, RuntimeRoot());
                effect = new Effect { Instance = instance, Prefab = prefab };
            }
            effect.Instance.transform.SetPositionAndRotation(Hit, prefab.transform.rotation);
            effect.ExpiresAt = loop ? double.PositiveInfinity : Time.unscaledTimeAsDouble + Mathf.Max(0.01f, seconds);
            activeEffects.Add(effect);
            effect.Instance.SetActive(true);
            return effect.Instance;
        }

        internal void StopEffect(GameObject instance)
        {
            if (!instance)
                return;
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                if (activeEffects[i].Instance != instance)
                    continue;
                RecycleEffect(i);
                return;
            }
        }

        internal void Clear()
        {
            BeginFrame();
            EndFrame();
            for (int i = activeEffects.Count - 1; i >= 0; i--)
                RecycleEffect(i);
        }

        private void LateUpdate()
        {
            double now = Time.unscaledTimeAsDouble;
            for (int i = activeEffects.Count - 1; i >= 0; i--)
                if (!activeEffects[i].Instance || now >= activeEffects[i].ExpiresAt)
                    RecycleEffect(i);
        }

        private void OnDisable() => Clear();

        private void RecycleEffect(int index)
        {
            var effect = activeEffects[index];
            activeEffects.RemoveAt(index);
            if (!effect.Instance)
                return;
            effect.Instance.SetActive(false);
            freeEffects[effect.Prefab].Push(effect);
        }

        private Transform RuntimeRoot()
        {
            if (!runtimeRoot)
            {
                runtimeRoot = new GameObject("Beat Lane Runtime").transform;
                runtimeRoot.SetParent(transform, false);
            }
            return runtimeRoot;
        }

        private SpriteRenderer MakeRenderer(string part, int order)
        {
            var instance = new GameObject(part);
            instance.transform.SetParent(RuntimeRoot(), false);
            var renderer = instance.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            var art = targetArt ? targetArt : laneArt;
            if (art)
                renderer.sortingLayerID = art.sortingLayerID;
            renderer.sortingOrder = (art ? art.sortingOrder : 0) + order;
            return renderer;
        }

        private static float HeightFor(Sprite sprite, float width) =>
            sprite ? width * sprite.bounds.size.y / Mathf.Max(0.001f, sprite.bounds.size.x) : width * 0.24f;

        private static void DrawPart(SpriteRenderer renderer, Sprite sprite, Color color, Vector3 point,
            float width, float height, float angle)
        {
            if (!fallback)
            {
                var texture = Texture2D.whiteTexture;
                fallback = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), texture.width);
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }
            renderer.sprite = sprite ? sprite : fallback;
            renderer.color = sprite ? Color.white : color;
            var bounds = renderer.sprite.bounds;
            var scale = new Vector3(width / Mathf.Max(0.001f, bounds.size.x),
                height / Mathf.Max(0.001f, bounds.size.y), 1);
            var rotation = Quaternion.Euler(0, 0, angle);
            var part = renderer.transform;
            part.localRotation = rotation;
            part.localScale = scale;
            part.localPosition = point - rotation * Vector3.Scale(bounds.center, scale);
            renderer.enabled = true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 0.8f);
            Gizmos.DrawWireSphere(Spawn, 0.12f);
            Gizmos.DrawWireSphere(Hit, 0.12f);
            Gizmos.DrawLine(Spawn, Hit);
        }
    }
}
