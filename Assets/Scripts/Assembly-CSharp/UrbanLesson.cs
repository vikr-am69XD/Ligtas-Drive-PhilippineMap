using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class UrbanLesson : MonoBehaviour
{
    [TextArea] public string instruction;
    public Vector3 direction;
    bool shown;
    void OnTriggerEnter(Collider other)
    {
        if(shown||!RuleBasedAI.Instance||RuleBasedAI.Instance.module!=DrivingModule.Tutorial)return;
        var player=other.GetComponentInParent<PrometeoCarController>();if(!player||player.isNPC)return;
        var body=player.GetComponent<Rigidbody>();if(body&&Vector3.Dot(body.linearVelocity,direction)<.1f)return;
        shown=true;if(TutorialRouteFlow.Instance){TutorialRouteFlow.Instance.ContextHint(instruction,transform.position);return;}if(TutorialManager.Instance)TutorialManager.Instance.ShowTutorial(instruction+"\n\nEnter: continue.");
    }
}

