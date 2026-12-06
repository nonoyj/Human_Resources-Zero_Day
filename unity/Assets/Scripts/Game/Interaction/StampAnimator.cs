// HR//0D -- APPROVE / REJECT stamp feedback.
// A short drop lands on the selected verdict object, gives one restrained impact response,
// then yields to the game's existing receipt/debrief. Motion is never the sole acknowledgement.
using System;
using UnityEngine;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Interaction
{
    public sealed class StampAnimator : MonoBehaviour
    {
        public Transform stampTransform;
        public SpriteRenderer stampRenderer;
        public Sprite approveSprite;
        public Sprite rejectSprite;
        [Range(0.05f, 1f)] public float duration = 0.32f;
        public bool reduceMotion;

        private bool _playing;
        private float _elapsed;
        private Vector3 _restPosition;
        private Action _onComplete;

        public bool IsPlaying { get { return _playing; } }

        public void Play(Decision decision, Action onComplete)
        {
            if (stampTransform == null) { if (onComplete != null) onComplete(); return; }
            if (stampRenderer != null)
                stampRenderer.sprite = decision == Decision.Approve ? approveSprite : rejectSprite;

            // Place the impression directly over the selected, persistent object. The stamp sprite is exactly
            // 56x20 px, so it stays inside the existing 74x24 touch target with a 9 px side margin.
            bool approve = decision == Decision.Approve;
            float centerX = approve
                ? HudRules.ApproveX + HudRules.StampW * 0.5f
                : HudRules.RejectX + HudRules.StampW * 0.5f;
            float centerYFromTop = HudRules.StampY + HudRules.StampH * 0.5f;
            _restPosition = PageTransform.TopLeftToWorld(centerX, centerYFromTop,
                                                         PageTransform.DefaultPpu,
                                                         PageTransform.DefaultHeight);
            stampTransform.localPosition = _restPosition;
            _onComplete = onComplete;
            _elapsed = 0f;
            _playing = true;
            stampTransform.gameObject.SetActive(true);

            if (reduceMotion)
            {
                Finish();
                return;
            }

            stampTransform.localPosition = _restPosition + new Vector3(0f, StampMotion.LiftUnits, 0f);
            stampTransform.localScale = Vector3.one;
        }

        public void Cancel()
        {
            _playing = false;
            _onComplete = null;
            ResetVisual();
            if (stampTransform != null) stampTransform.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = duration > 0f ? Mathf.Clamp01(_elapsed / duration) : 1f;
            float lift, scaleX, scaleY;
            StampMotion.Sample(t, out lift, out scaleX, out scaleY);
            stampTransform.localPosition = _restPosition + new Vector3(0f, lift, 0f);
            stampTransform.localScale = new Vector3(scaleX, scaleY, 1f);
            if (t >= 1f) Finish();
        }

        private void Finish()
        {
            _playing = false;
            ResetVisual();
            // Deactivating this object synchronously invokes OnDisable in Unity. Capture and clear first,
            // otherwise OnDisable erases the only reference to the verdict/debrief completion callback.
            var done = _onComplete;
            _onComplete = null;
            if (stampTransform != null) stampTransform.gameObject.SetActive(false);
            if (done != null) done();
        }

        private void ResetVisual()
        {
            if (stampTransform == null) return;
            stampTransform.localPosition = _restPosition;
            stampTransform.localScale = Vector3.one;
            stampTransform.localRotation = Quaternion.identity;
        }

        private void OnDisable()
        {
            _playing = false;
            _onComplete = null;
            ResetVisual();
        }
    }

}
