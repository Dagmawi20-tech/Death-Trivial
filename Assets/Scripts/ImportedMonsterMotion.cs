using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

public class ImportedMonsterMotion : MonoBehaviour
{
    PlayableGraph graph;
    AnimationClipPlayable walk, attack;
    AnimationMixerPlayable mixer;
    float age;
    void Start()
    {
        Animator animator = GetComponentInChildren<Animator>();
        AnimationClip w = Resources.Load<AnimationClip>("DeathTrivial/Imported/GolemWalk");
        AnimationClip a = Resources.Load<AnimationClip>("DeathTrivial/Imported/GolemAttack");
        if (animator == null || w == null || a == null)
            return;
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create("Golem approach and attack");
        var output = AnimationPlayableOutput.Create(graph, "Golem", animator);
        mixer = AnimationMixerPlayable.Create(graph, 2);
        walk = AnimationClipPlayable.Create(graph, w);
        attack = AnimationClipPlayable.Create(graph, a);
        graph.Connect(walk, 0, mixer, 0);
        graph.Connect(attack, 0, mixer, 1);
        mixer.SetInputWeight(0, 1);
        mixer.SetInputWeight(1, 0);
        output.SetSourcePlayable(mixer);
        graph.Play();
    }

    void Update()
    {
        if (!graph.IsValid())
            return;
        age += Time.deltaTime;
        float weight = Mathf.Clamp01((age - .8f) / .2f);
        attack.SetTime(Mathf.Max(0, age - .8f));
        mixer.SetInputWeight(0, 1 - weight);
        mixer.SetInputWeight(1, weight);
    }

    void OnDestroy()
    {
        if (graph.IsValid())
            graph.Destroy();
    }
}
