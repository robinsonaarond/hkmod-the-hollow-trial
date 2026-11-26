using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gauntlet.Mod
{
    internal sealed class SlyShop : IDisposable
    {
        internal static readonly (string Scene, string Path) Preload = ("Room_shop", "Basement Closed/Sly Shop");
        private const float BoothScale = 1.5f;
        private GameObject booth;
        private Texture2D boothArt;
        private Sprite boothSprite;
        internal Vector3 Position => booth.transform.position;

        internal static GameObject Resolve(Dictionary<string, Dictionary<string, GameObject>> preloads)
            => preloads.TryGetValue(Preload.Scene, out var scene) && scene.TryGetValue(Preload.Path, out var sly) ? sly : null;

        internal void Place(GameObject template, float left, float bellHeight)
        {
            Dispose();
            boothArt = EmbeddedArt.Load("Gauntlet.sly-booth.png");
            boothSprite = Sprite.Create(boothArt, new Rect(0, 0, boothArt.width, boothArt.height),
                new Vector2(0.5f, 0.5f), boothArt.height / (3.4f * BoothScale));
            booth = new GameObject("Gauntlet.SlyBooth");
            booth.layer = template.layer;
            // Keep the wall edge aligned and the taller awning below the roof.
            booth.transform.position = new Vector3(left + 1.5f * BoothScale, bellHeight - 0.8f, 0.85f);
            booth.AddComponent<SpriteRenderer>().sprite = boothSprite;

            var inactive = new GameObject("Gauntlet.InactiveShop");
            inactive.SetActive(false);
            GameObject merchant;
            try
            {
                merchant = UnityEngine.Object.Instantiate(template, inactive.transform);
                merchant.SetActive(false);
                merchant.transform.SetParent(booth.transform, false);
            }
            finally { UnityEngine.Object.Destroy(inactive); }
            merchant.name = "Gauntlet.Sly";
            merchant.transform.localPosition = new Vector3(0.08f * BoothScale, -0.57f * BoothScale, -0.35f);
            foreach (Transform child in merchant.transform) child.gameObject.SetActive(false);
            foreach (var behaviour in merchant.GetComponents<MonoBehaviour>())
                if (!(behaviour is tk2dSprite) && !(behaviour is tk2dSpriteAnimator)) behaviour.enabled = false;
            foreach (var collider in merchant.GetComponents<Collider2D>()) collider.enabled = false;
            merchant.SetActive(true);
            var renderer = merchant.GetComponent<Renderer>();
            renderer.enabled = true;
            merchant.GetComponent<tk2dSpriteAnimator>().Play("Sit Idle");
            var bounds = renderer.bounds;
            if (bounds.size.y > 1.04f) merchant.transform.localScale *= 1.04f / bounds.size.y;
            bounds = renderer.bounds;
            var sill = booth.transform.TransformPoint(merchant.transform.localPosition);
            merchant.transform.position += new Vector3(sill.x - bounds.center.x, sill.y - bounds.min.y, 0);
            Physics2D.SyncTransforms();
        }

        internal bool IsNearby(Transform knight) => booth != null && knight != null &&
            ((Vector2)(Position - knight.position)).sqrMagnitude < 3.1f * 3.1f;

        public void Dispose()
        {
            if (booth != null) { booth.SetActive(false); UnityEngine.Object.Destroy(booth); }
            if (boothSprite != null) UnityEngine.Object.Destroy(boothSprite);
            if (boothArt != null) UnityEngine.Object.Destroy(boothArt);
            booth = null;
            boothSprite = null;
            boothArt = null;
        }
    }
}
