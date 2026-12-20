using UnityEngine;

// Sur le personnage Mixamo du joueur (meme objet que l'Animator) :
// la main droite va tenir le ticket / la boisson / la cigarette, et les doigts se referment.
[RequireComponent(typeof(Animator))]
public class HandIK : MonoBehaviour
{
    [Tooltip("Correction d'orientation de la main (a ajuster si la main est tordue)")]
    public Vector3 rotationOffset = new Vector3(0f, -90f, -90f);
    [Range(-1f, 1f)] public float fingerCurl = 0.55f;
    [Range(-1f, 1f)] public float thumbCurl = 0.3f;
    public bool hideHead = true;

    Animator anim;
    float weight;
    Transform target;
    HumanPoseHandler poseHandler;
    HumanPose pose;
    int[] fingerMuscles;
    int[] thumbMuscles;

    void Awake()
    {
        anim = GetComponent<Animator>();
        anim.applyRootMotion = false;
        if (anim.isHuman)
        {
            poseHandler = new HumanPoseHandler(anim.avatar, transform);
            System.Collections.Generic.List<int> f = new System.Collections.Generic.List<int>();
            System.Collections.Generic.List<int> th = new System.Collections.Generic.List<int>();
            string[] names = HumanTrait.MuscleName;
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                if (!n.StartsWith("RightHand.") || !n.Contains("Stretched")) continue;
                if (n.Contains("Thumb")) th.Add(i); else f.Add(i);
            }
            fingerMuscles = f.ToArray();
            thumbMuscles = th.ToArray();
        }
    }

    Transform CurrentTarget()
    {
        if (ScratchTicket.Instance != null && ScratchTicket.Instance.Grip != null) return ScratchTicket.Instance.Grip;
        if (Inventory.Instance != null && Inventory.Instance.Grip != null) return Inventory.Instance.Grip;
        return null;
    }

    void Update()
    {
        Transform t = CurrentTarget();
        if (t != null) target = t;
        weight = Mathf.MoveTowards(weight, t != null ? 1f : 0f, Time.deltaTime * 4f);
    }

    void OnAnimatorIK(int layer)
    {
        if (anim == null) return;
        if (weight <= 0.001f || target == null)
        {
            anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            return;
        }
        anim.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        anim.SetIKRotationWeight(AvatarIKGoal.RightHand, weight);
        anim.SetIKPosition(AvatarIKGoal.RightHand, target.position);
        anim.SetIKRotation(AvatarIKGoal.RightHand, target.rotation * Quaternion.Euler(rotationOffset));
        anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, weight * 0.6f);
        anim.SetIKHintPosition(AvatarIKHint.RightElbow, transform.position + transform.right * 0.45f + Vector3.up * 1.1f);
    }

    void LateUpdate()
    {
        if (hideHead && anim != null && anim.isHuman)
        {
            Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) head.localScale = Vector3.one * 0.001f;
        }
        if (poseHandler == null || weight <= 0.01f) return;
        poseHandler.GetHumanPose(ref pose);
        foreach (int m in fingerMuscles) pose.muscles[m] = Mathf.Lerp(pose.muscles[m], fingerCurl, weight);
        foreach (int m in thumbMuscles) pose.muscles[m] = Mathf.Lerp(pose.muscles[m], thumbCurl, weight);
        poseHandler.SetHumanPose(ref pose);
    }
}
