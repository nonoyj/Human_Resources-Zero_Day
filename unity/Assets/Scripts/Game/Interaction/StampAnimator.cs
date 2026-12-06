// HR//0D -- APPROVE / REJECT physical handled-stamp feedback.
// The entire handled object swings around a top pivot; the die, not a detached overlay, meets the chosen pad.
using System;
using UnityEngine;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Interaction
{
    public sealed class StampAnimator : MonoBehaviour
    {
        public Transform stampTransform;
        public Transform visualTransform;
        public SpriteRenderer stampRenderer;
        public Sprite approveSprite;
        public Sprite rejectSprite;
        [Range(0.05f, 1f)] public float duration = 0.54f;
        public bool reduceMotion;
        public float spriteHeightPixels = 56f;

        private bool _playing;
        private float _elapsed;
        private Vector3 _targetFacePosition;
        private float _sideSign = 1f;
        private Action _onComplete;

        public bool IsPlaying { get { return _playing; } }

        public void Play(Decision decision, Action onComplete)
        {
            if (stampTransform == null) { if (onComplete != null) onComplete(); return; }
            bool approve = decision == Decision.Approve;
            if (stampRenderer != null)
                stampRenderer.sprite = approve ? approveSprite : rejectSprite;
            if (visualTransform == null) visualTransform = stampTransform;

            // Keep both existing verdict hit rectangles, labels and routes fixed. The die face lands at
            // the same 56x20 impression center used before; the 40x56 handled silhouette swings above it.
            float centerX = approve
                ? HudRules.ApproveX + HudRules.StampW * 0.5f
                : HudRules.RejectX + HudRules.StampW * 0.5f;
            float centerYFromTop = HudRules.StampY + HudRules.StampH * 0.5f;
            _targetFacePosition = PageTransform.TopLeftToWorld(centerX, centerYFromTop,
                PageTransform.DefaultPpu, PageTransform.DefaultHeight);
            _sideSign = approve ? 1f : -1f;
            _onComplete = onComplete;
            _elapsed = 0f;
            _playing = true;
            stampTransform.gameObject.SetActive(true);

            if (reduceMotion)
            {
                Finish();
                return;
            }
            ApplyPose(0f);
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
            ApplyPose(t);
            if (t >= 1f) Finish();
        }

        private void ApplyPose(float t)
        {
            float dx, dy, angle, scaleX, scaleY;
            StampMotion.SampleSwing(t, _sideSign, out dx, out dy, out angle, out scaleX, out scaleY);
            visualTransform.localScale = new Vector3(scaleX, scaleY, 1f);
            visualTransform.localPosition = new Vector3(0f, -spriteHeightPixels / 32f * scaleY, 0f);
            stampTransform.localEulerAngles = new Vector3(0f, 0f, angle);

            // Keep the rubber die's bottom-center on its sampled arc. This makes rotation read as one rigid
            // object pivoting, while the separate trajectory makes the face actually travel into the pad.
            float angleRad = angle * 0.017453292519943295f;
            float dieBottom = spriteHeightPixels / 16f * scaleY;
            float bottomX = (float)Math.Sin(angleRad) * dieBottom;
            float bottomY = -(float)Math.Cos(angleRad) * dieBottom;
            stampTransform.localPosition = new Vector3(
                _targetFacePosition.x + dx / PageTransform.DefaultPpu - bottomX,
                _targetFacePosition.y + dy / PageTransform.DefaultPpu - bottomY,
                _targetFacePosition.z);
        }

        private void Finish()
        {
            _playing = false;
            ResetVisual();
            // Capture before SetActive(false); Unity synchronously invokes OnDisable on this object.
            var done = _onComplete;
            _onComplete = null;
            if (stampTransform != null) stampTransform.gameObject.SetActive(false);
            if (done != null) done();
        }

        private void ResetVisual()
        {
            if (stampTransform != null)
            {
                stampTransform.localEulerAngles = Vector3.zero;
                stampTransform.localRotation = Quaternion.identity;
                if (_targetFacePosition.x != 0f || _targetFacePosition.y != 0f)
                    stampTransform.localPosition = new Vector3(_targetFacePosition.x,
                        _targetFacePosition.y + spriteHeightPixels / 16f, _targetFacePosition.z);
            }
            if (visualTransform != null)
            {
                visualTransform.localPosition = new Vector3(0f, -spriteHeightPixels / 32f, 0f);
                visualTransform.localScale = Vector3.one;
                visualTransform.localEulerAngles = Vector3.zero;
            }
        }

        private void OnDisable()
        {
            _playing = false;
            _onComplete = null;
            ResetVisual();
        }
    }
}
