// HR//0D -- one gameplay builder, used by BOTH the editor menu and Play mode.
// Assembly: HRZeroDay.Game
//
// WHY THIS EXISTS: before this file the desk could only be assembled by HR//0D > Build Desk Scene,
// an editor-only menu action. A fresh checkout had no .unity scene, so pressing Play did nothing and
// the game looked broken even though every rule was implemented. Putting the whole assembly in the
// runtime assembly means GameBoot can build the same scene at Play time, and the editor menu can
// build exactly the same scene for a player build. No behaviour lives here: it places the objects
// that the pure rules in DeskSession/EvidenceLedger already own.
using System;
using HRZeroDay.Core;
using HRZeroDay.Core.Data;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class DeskRuntimeScene
    {
        public const float TouchPaddingPx = 6f;

        /// <summary>Builds desk art + every gameplay object the first minute needs.</summary>
        public static Transform BuildGameplay(DeskLayout layout, Transform parent)
        {
            var root = DeskSceneBuilder.Build(layout, parent);
            BuildHotspots(root, layout);
            BuildOverlay(root, layout);
            var stamp = BuildStamp(root);
            BuildLetter(root, layout);

            var decision = root.gameObject.AddComponent<DecisionInputController>();
            var bootstrap = root.gameObject.AddComponent<DeskBootstrap>();
            decision.stamps = stamp;               // the stamp lives in the same root; make the link explicit
            root.gameObject.AddComponent<GameInputRouter>();
            return root;
        }

        public static void ConfigureCamera(Camera cam, CanvasSpec spec)
        {
            DeskSceneBuilder.ConfigureCamera(cam, spec);
        }

        private static void BuildHotspots(Transform root, DeskLayout layout)
        {
            var app = root.Find("L_applicant");
            if (app == null) return;

            var hotspots = new GameObject("Hotspots").transform;
            hotspots.SetParent(app, false);

            float ppu = layout.canvas.pixelsPerUnit;
            const float spriteW = 192f;
            const float spriteH = 216f;
            // The placement maths lives in HotspotHitTest so the headless reach test calls the SAME
            // code. When these were duplicated, the test agreed with itself and the game put every
            // hotspot at the applicant's centre (9 of 9 unreachable, found 2026-11-26).
            var applicant = layout.Layer("applicant");
            float scale = applicant.scaleFactor > 0f ? applicant.scaleFactor : 1f;

            for (int i = 0; i < layout.hotspots.Count; i++)
            {
                var hp = layout.hotspots[i];
                var go = new GameObject("HS_" + hp.artifact);
                go.transform.SetParent(hotspots, false);

                var centre = HotspotHitTest.HotspotCentreCanvas(applicant.anchor[0], applicant.anchor[1],
                                                                scale, hp.rect);
                var parentCentre = HotspotHitTest.LayerCentre(applicant.anchor[0], applicant.anchor[1],
                                                              scale, (int)spriteW, (int)spriteH);
                var local = HotspotHitTest.HotspotLocalPositionUnits(centre, parentCentre, ppu, scale);
                go.transform.localPosition = new Vector3((float)local.X, (float)local.Y, 0f);

                var size = HotspotHitTest.HotspotColliderSizeUnits(hp.rect, ppu, TouchPaddingPx);
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2((float)size.X, (float)size.Y);
                box.isTrigger = true;
                var tap = go.AddComponent<HotspotInteractor>();
                tap.artifact = hp.artifact;
                tap.sizeInUnits = box.size;   // kept in sync with the collider used by GameInputRouter

                // The target: corner brackets in canvas px, sized to the collider, sorted above the desk
                // props (10) so the hands and shadow brackets are not hidden by the front lip.
                var outlineGo = new GameObject("Outline");
                outlineGo.transform.SetParent(go.transform, false);
                var outline = outlineGo.AddComponent<SpriteRenderer>();
                int ow = Mathf.RoundToInt((hp.rect[2] + TouchPaddingPx * 2f));
                int oh = Mathf.RoundToInt((hp.rect[3] + TouchPaddingPx * 2f));
                outline.sprite = HotspotOutline.Make(ow, oh, 4);
                outline.sortingOrder = 11;
                HotspotOutline.SetRest(outline);
                tap.outline = outline;
            }
        }

        private static void BuildOverlay(Transform root, DeskLayout layout)
        {
            float ppu = layout.canvas.pixelsPerUnit;

            var overlayGo = new GameObject("HR_EvidenceOverlay");
            overlayGo.transform.SetParent(root, false);
            var overlay = overlayGo.AddComponent<DeskEvidenceOverlay>();
            overlay.referenceWidth = layout.canvas.width;
            overlay.referenceHeight = layout.canvas.height;
            overlay.pixelsPerUnit = ppu;

            var ring = new GameObject("MagnifierRing");
            ring.transform.SetParent(overlayGo.transform, false);
            var ringSprite = ring.AddComponent<SpriteRenderer>();
            // tooltip_9slice is a CREAM sheet: as a "ring" stretched x2 it read as a blank white card over
            // the applicant's face (2026-11-26). panel_active is the dark variant with the accent border.
            ringSprite.sprite = SpriteOrFallback("art/kit/ui/panel_active_9slice.png");
            ringSprite.color = new Color32(0xff, 0xff, 0xff, 0xcc);
            ringSprite.sortingOrder = 59;
            overlay.magnifierRing = ring.transform;
            ring.SetActive(false);

            var callout = new GameObject("Callout");
            callout.transform.SetParent(overlayGo.transform, false);
            // Placed by the overlay itself, from its top-right anchor in canvas px (Repaint). The old line
            // divided canvas px straight by Ppu and ignored the canvas centre -- exactly the maths
            // PageTransform now owns, so it lives there and only there.

            var panel = new GameObject("Panel");
            panel.transform.SetParent(callout.transform, false);
            var panelSprite = panel.AddComponent<SpriteRenderer>();
            panelSprite.sortingOrder = 60;      // above the desk props (10); the letter (190) covers it anyway
            overlay.callout = callout.transform;
            // The panel's texture, size and text are painted by the overlay itself (TextPanel), from the
            // same 5x7 atlas as the CRT -- not two TextMeshes in the engine's font, which is what made the
            // read-out 3 px tall and unreadable.
            overlay.Initialise(panel);
            callout.SetActive(false);
        }

        private static StampAnimator BuildStamp(Transform root)
        {
            var stamp = new GameObject("Stamp");
            stamp.transform.SetParent(root, false);
            var body = new GameObject("HandledStampBody");
            body.transform.SetParent(stamp.transform, false);
            var sprite = body.AddComponent<SpriteRenderer>();
            var approved = SpriteOrFallback("art/kit/stamps/handstamp_approve.png");
            sprite.sprite = approved;
            // The whole handled silhouette swings above the HUD, with its die face meeting the unchanged pad.
            sprite.sortingOrder = GameHudObjects.HudOrder + 1;
            var anim = stamp.AddComponent<StampAnimator>();
            anim.stampTransform = stamp.transform;
            anim.visualTransform = body.transform;
            anim.stampRenderer = sprite;
            anim.approveSprite = approved;
            anim.rejectSprite = SpriteOrFallback("art/kit/stamps/handstamp_reject.png");
            anim.spriteHeightPixels = 56f;
            stamp.SetActive(false);
            return anim;
        }

        /// <summary>
        /// THE LETTER IS NOT A SPRITE ANY MORE (v130.30, BUG-111's third attempt).
        ///
        /// This used to build three things: a full-screen cream plate, a child `Text` SpriteRenderer for the
        /// composited page, and the `LetterView` that owned both. The player's two blank pages measured
        /// identical (381,150 cream px, 0 ink) and the help page on the same screen -- painted into the HUD's
        /// own texture -- was perfect, so the page is painted by the HUD now and the two renderers are dead
        /// weight. They are removed rather than left assigned: a `textLayer` nothing draws through is a
        /// renderer a future round would "fix" instead of deleting, and the audit flagged exactly that.
        ///
        /// What remains is the component the game asks for, on a plain GameObject: it holds the open page, the
        /// session and the page index, and `GameHudObjects.Paint` draws it.
        /// </summary>
        private static void BuildLetter(Transform root, DeskLayout layout)
        {
            if (root == null) return;
            var go = new GameObject(LetterView.RootName);
            go.transform.SetParent(root, false);
            var view = go.AddComponent<LetterView>();
            view.root = go;
            go.SetActive(false);      // nothing is open until the player presses LETTER
        }

        /// <summary>Art is published by the setup menu; a missing sprite must never stop Play mode.</summary>
        private static Sprite SpriteOrFallback(string resourcePath)
        {
            try
            {
                var entry = SpriteManifest.Load().Find(resourcePath);
                return DeskSceneBuilder.LoadPrimarySprite(entry);
            }
            catch (Exception)
            {
                return SolidSprite();
            }
        }

        /// <summary>
        /// TextMesh in Unity is a Component, NOT a Renderer: `text.sortingOrder` is a compile error
        /// (CS1061) and `text.GetComponent<MeshRenderer>()` is where the order actually lives. Asking a
        /// SpriteRenderer for a MeshRenderer throws at Play, so both mistakes have shipped once each
        /// (BUG-042, BUG-048). This is the only place in the game that touches a TextMesh's order.
        /// </summary>
        public static void SetTextMeshSorting(TextMesh mesh, int order)
        {
            if (mesh == null) return;
            var renderer = mesh.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = order;
        }

        private static Sprite SolidSprite()
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { new Color(1f, 1f, 1f, 1f) });
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
