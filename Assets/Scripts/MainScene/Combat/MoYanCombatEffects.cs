using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class MoYanCombatEffects : MonoBehaviour
{
    public const string SwimTag = "Swim";
    public const int GatherCue = 0, DiveCue = 1, RecoilCue = 3, WeakPointCue = 4;

    [SerializeField] private ParticleSystem[] swimParticles;
    [SerializeField] private TrailRenderer[] swimTrails;
    [SerializeField] private LineRenderer[] swimStrokes;
    [SerializeField] private ParticleSystem[] actionCues;

    private Animator animator;
    private bool swimming;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        foreach (var trail in swimTrails) trail.widthMultiplier *= transform.lossyScale.x;
        foreach (var stroke in swimStrokes) stroke.widthMultiplier *= transform.lossyScale.x;
    }

    private void LateUpdate()
    {
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsTag(SwimTag) && animator.IsInTransition(0)) state = animator.GetNextAnimatorStateInfo(0);
        bool active = state.IsTag(SwimTag);
        if (active != swimming)
        {
            swimming = active;
            foreach (var particles in swimParticles)
            {
                if (active) particles.Play();
                else particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
            foreach (var trail in swimTrails) trail.emitting = active;
            foreach (var stroke in swimStrokes) stroke.enabled = active;
        }
        if (!active) return;

        float phase = state.normalizedTime * Mathf.PI * 4f;
        for (int i = 0; i < swimStrokes.Length; i++)
        {
            var stroke = swimStrokes[i];
            float side = i == 0 ? -1f : 1f;
            float wave = phase + i * 1.6f;
            for (int point = 0; point < stroke.positionCount; point++)
            {
                float t = point / (stroke.positionCount - 1f);
                float arc = Mathf.Sin(t * Mathf.PI);
                var offset = new Vector3(
                    side * (.072f + (.13f + .035f * Mathf.Sin(wave)) * arc),
                    arc * (.073f + .062f * Mathf.Sin(wave - 2.3f * t)),
                    (.5f - t) * (i == 2 ? .35f : .62f));
                stroke.SetPosition(point, stroke.transform.position + transform.TransformVector(offset));
            }
        }
    }

    public void PlayCue(int cue)
    {
        var particles = actionCues[cue];
        particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        particles.Play();
    }

    private void OnDisable()
    {
        swimming = false;
        foreach (var particles in swimParticles)
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach (var stroke in swimStrokes) stroke.enabled = false;
        foreach (var trail in swimTrails)
        {
            trail.emitting = false;
            trail.Clear();
        }
    }
}

