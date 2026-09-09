using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class ApprovedCoverAssetTests
{
    [Test]
    public void ApprovedSpritesMatchPlayerPixelDensityAndKeepCoverBindings()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/CombatValidationScene.unity", OpenSceneMode.Additive);
        try
        {
            var covers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CoverObstacle>(true)).ToArray();
            Assert.AreEqual(3, covers.Length);
            var flow = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CombatValidationFlow>(true)).Single();
            CollectionAssert.AreEquivalent(covers, flow.Covers);
            foreach (var cover in covers)
            {
                bool stump = cover.name == "ForestStump_Right";
                var renderer = cover.GetComponentsInChildren<SpriteRenderer>(true).Single();
                string path = "Assets/Sprite/Environment/Forest/" + (stump ? "stump_v01.png" : "small_rock_v02.png");
                Assert.AreEqual(path, AssetDatabase.GetAssetPath(renderer.sprite));
                Assert.AreEqual(50f, renderer.sprite.pixelsPerUnit);
                Assert.AreEqual(Vector3.one, renderer.transform.lossyScale);
                Assert.That(renderer.bounds.size.x, Is.EqualTo(0.48f).Within(0.001f));
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(FilterMode.Point, importer.filterMode);
                Assert.IsFalse(importer.mipmapEnabled);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
                Assert.IsTrue(cover.gameObject.activeSelf);
                Assert.IsTrue(cover.CompareTag("Wall"));
                Assert.AreEqual(LayerMask.NameToLayer("Wall"), cover.gameObject.layer);
                var collider = cover.GetComponent<BoxCollider2D>();
                Assert.IsTrue(collider.enabled);
                Assert.IsFalse(collider.isTrigger);
                Assert.AreEqual(new Vector2(0.4f, stump ? 0.18f : 0.14f), collider.size);
                Assert.AreEqual(Vector2.zero, collider.offset);
                // Stump has one transparent row below its bottom-centered visible base.
                float visibleBottom = renderer.bounds.min.y + (stump ? 0.02f : 0f);
                Assert.That(visibleBottom, Is.EqualTo(collider.bounds.min.y).Within(0.001f));
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
}
