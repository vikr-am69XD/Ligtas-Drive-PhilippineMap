using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class UrbanTurnAssessment : MonoBehaviour
{
    public bool left;
    public Vector3 approach;
    bool scored;
    void OnTriggerEnter(Collider other)
    {
        if(scored)return;var car=other.GetComponentInParent<PrometeoCarController>();if(!car||car.isNPC)return;
        var body=car.GetComponent<Rigidbody>();if(body&&Vector3.Dot(body.linearVelocity,approach)<.1f)return;
        if(!RuleBasedAI.Instance||!RuleBasedAI.Instance.Evaluates(DrivingSkill.TurnSignal))return;
        scored=true;var signal=car.GetComponent<TurnSignalController>();if(!signal)signal=Object.FindFirstObjectByType<TurnSignalController>();
        RuleBasedAI.Instance.ReportTurnSignal(signal&&(left?signal.leftOn&&!signal.rightOn:signal.rightOn&&!signal.leftOn));
    }
}
