using UnityEditor;
using UnityEngine;

namespace BeatLane.Editor
{
    internal static class LaneViewSetup
    {
        private const string Root = "Packages/com.beatlane.timeline/Runtime";

        [MenuItem("GameObject/Beat Lane/Lane View", false, 10)]
        private static void CreateFromMenu(MenuCommand command)
        {
            var parent = (command.context as GameObject)?.transform;
            var view = CreateInScene(parent, "Lane View");
            Undo.RegisterCreatedObjectUndo(view.gameObject, "Create Lane View");
            Selection.activeGameObject = view.gameObject;
        }

        internal static LaneView CreateInScene(Transform parent, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Lane View.prefab");
            var root = prefab ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent) : Build();
            if (!prefab)
                root.transform.SetParent(parent, false);
            root.name = name;
            if (prefab)
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            return root.GetComponent<LaneView>();
        }

        internal static GameObject Build()
        {
            var root = new GameObject("Lane View", typeof(LaneView), typeof(BoxCollider2D));
            var spawn = Child(root, "Spawn Point", new Vector2(0, 2.45f));
            var hit = Child(root, "Hit Point", new Vector2(0, -1.7f));
            var collider = root.GetComponent<BoxCollider2D>();
            collider.offset = new Vector2(0, 0.2f);
            collider.size = new Vector2(1.04f, 4.8f);
            collider.isTrigger = true;

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Lane Square.png");
            var laneArt = AddArt(root, "Lane Art", sprite, collider.offset, collider.size,
                new Color32(41, 57, 75, 255), 0);
            var targetArt = AddArt(root, "Target Art", sprite, hit.localPosition, new Vector2(1.04f, 0.13f),
                new Color32(255, 199, 106, 255), 1);
            using var view = new SerializedObject(root.GetComponent<LaneView>());
            view.FindProperty("spawnPoint").objectReferenceValue = spawn;
            view.FindProperty("hitPoint").objectReferenceValue = hit;
            view.FindProperty("inputArea").objectReferenceValue = collider;
            view.FindProperty("laneArt").objectReferenceValue = laneArt;
            view.FindProperty("targetArt").objectReferenceValue = targetArt;
            view.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static Transform Child(GameObject root, string name, Vector2 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(root.transform, false);
            child.localPosition = position;
            return child;
        }

        private static SpriteRenderer AddArt(GameObject root, string name, Sprite sprite, Vector2 position,
            Vector2 size, Color tint, int order)
        {
            var child = Child(root, name, position);
            child.localScale = new Vector3(size.x, size.y, 1);
            var art = child.gameObject.AddComponent<SpriteRenderer>();
            art.sprite = sprite;
            art.color = tint;
            art.sortingOrder = order;
            return art;
        }
    }
}
