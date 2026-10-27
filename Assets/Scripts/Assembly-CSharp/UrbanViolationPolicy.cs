// FDM Volume 1, printed p.17 (PDF p.23), supplies 1/3/5 demerit tiers.
// It does not assign every simulated mistake to a legal offence category.
// These are explicit game risk ratings, not claims about official fines or
// individual legal classifications. Collisions remain the highest risk tier.
public static class UrbanViolationPolicy
{
    public static int Weight(ViolationFeedback.Severity severity)=>severity==ViolationFeedback.Severity.Minor?1:severity==ViolationFeedback.Severity.Moderate?3:5;
    public static ViolationFeedback.Severity Classify(DrivingSkill skill)=>skill==DrivingSkill.TurnSignal?ViolationFeedback.Severity.Minor:skill==DrivingSkill.SchoolZone?ViolationFeedback.Severity.Moderate:ViolationFeedback.Severity.Serious;
}
