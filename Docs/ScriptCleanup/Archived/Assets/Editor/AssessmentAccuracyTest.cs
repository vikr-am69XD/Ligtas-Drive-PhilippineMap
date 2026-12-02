using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AssessmentAccuracyTest
{
    static readonly string[] scenes = { "TutorialModule", "TrafficSignModule", "PedestrianAndYieldingModule", "AdaptiveModule" };
    static int index, stage, events;
    static bool result;
    static DrivingSkill recorded;
    static double after;
    static PrometeoCarController player;
    static Rigidbody body;
    static Collider contact;
    static AssessmentAccuracyTest() { EditorApplication.update += Tick; }
    static T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
    static void Need(bool condition, string message) { if (!condition) throw new Exception(scenes[index] + ": " + message); }
    static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    static void Send(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
    static void Activate(Component target) { for (var t = target.transform; t; t = t.parent) t.gameObject.SetActive(true); }
    static void MoveFront(Vector3 line, Vector3 direction, float distance, float speed = 0)
    {
        player.transform.SetPositionAndRotation(line + Vector3.up + direction * distance, Quaternion.LookRotation(direction));
        body.position = player.transform.position; body.rotation = player.transform.rotation;
        Physics.SyncTransforms();
        player.transform.position += direction * (distance - DrivingAssessmentGeometry.FrontDistance(player, line, direction));
        body.position = player.transform.position; body.linearVelocity = direction * speed;
        Physics.SyncTransforms();
    }
    static void Expect(int before, DrivingSkill skill, bool passed, string message) => Need(events == before + 1 && recorded == skill && result == passed, message + " (events=" + events + ", before=" + before + ", result=" + result + ")");
    public static void Run() { File.WriteAllText("Docs/AssessmentAccuracy/tests.txt", ""); SessionState.SetBool("AssessmentAccuracyTest", true); EditorApplication.isPlaying = true; }
    static void Tick()
    {
        if (!SessionState.GetBool("AssessmentAccuracyTest", false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (stage == 0) { EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/" + scenes[index] + ".unity", new LoadSceneParameters(LoadSceneMode.Single)); after = EditorApplication.timeSinceStartup + 3; stage = 1; return; }
            if (EditorApplication.timeSinceStartup < after) return;
            foreach (var l in All<UrbanLesson>()) l.gameObject.SetActive(false);
            foreach (var l in All<DrivingLesson>()) l.gameObject.SetActive(false);
            foreach (var l in All<TutorialTrigger>()) l.gameObject.SetActive(false);
            for (int i = 0; TutorialManager.Instance && TutorialManager.Instance.IsOpen && i < 100; i++) TutorialManager.Instance.CloseTutorial();
            Time.timeScale = 1;
            RuleBasedAI.Instance.module = DrivingModule.Tutorial; // Exercise every rule without adaptive filtering or a five-error lockout.
            events = 0; RuleBasedAI.Instance.AttemptRecorded += (skill, passed) => { events++; recorded = skill; result = passed; };
            player = All<PrometeoCarController>().First(c => !c.isNPC && c.GetComponent<PedestrianCollisionSafety>());
            player.enabled = false; body = player.GetComponent<Rigidbody>(); body.useGravity = false; body.isKinematic = false;
            contact = player.GetComponentsInChildren<Collider>().First(c => !c.isTrigger && !(c is WheelCollider));
            foreach (var c in player.GetComponentsInChildren<Collider>()) c.enabled = c == contact;
            foreach (var d in All<RoadTrafficDriver>()) d.enabled = false;
            foreach (var e in All<RouteBYieldEncounter>()) e.enabled = false;
            foreach (var c in All<IntersectionController>()) { c.StopAllCoroutines(); c.crossing = null; }
            Stops(); Signals(); Pedestrians(); Speeds();
            File.AppendAllText("Docs/AssessmentAccuracy/tests.txt", "PASS " + scenes[index] + ": all stop zones; four signal approaches and six lens heads; pedestrian own-lane/cleared/despawn cases; speed tolerance, transient/sustained excess, measured HUD speed and larger layout.\n");
            index++; stage = 0; if (index == scenes.Length) Finish(true);
        }
        catch (Exception e) { File.AppendAllText("Docs/AssessmentAccuracy/tests.txt", "FAIL " + e + "\n"); Debug.LogException(e); Finish(false); }
    }
    static void Stops()
    {
        foreach (var z in All<StopSignZone>())
        {
            Activate(z); z.enabled = false; z.enabled = true;
            var dir = z.approachDirection;
            MoveFront(z.LinePosition, dir, -1); Send(z, "OnTriggerEnter", contact);
            for (int i = 0; i < 4; i++) z.Evaluate(.51f);
            int before = events; MoveFront(z.LinePosition, dir, .3f, 1); z.Evaluate(.02f);
            Expect(before, DrivingSkill.StopSign, true, z.name + " rejected a full stop before its line");
            z.Evaluate(.1f); Send(z, "OnTriggerExit", contact); Need(events == before + 1, "Stop duplicated score");
            z.enabled = false; z.enabled = true;
            MoveFront(z.LinePosition, dir, -2, 3); Send(z, "OnTriggerEnter", contact); z.Evaluate(.1f);
            before = events; MoveFront(z.LinePosition, dir, .3f, 3); z.Evaluate(.02f);
            Expect(before, DrivingSkill.StopSign, false, z.name + " accepted a rolling stop");
            z.enabled = false; z.enabled = true;
            MoveFront(z.LinePosition, -dir, -1); before = events; Send(z, "OnTriggerEnter", contact); Send(z, "OnTriggerExit", contact);
            Need(events == before, "Opposite direction or retreat scored a stop violation"); z.enabled = false;
        }
    }
    static void Signals()
    {
        var points = All<IntersectionStopPoint>(); var heads = All<TrafficLightVisuals>();
        Need(heads.Single(h => h.name.StartsWith("East Overhead")).linkedStopPoint.name.StartsWith("West Approach"), "East overhead has wrong approach");
        Need(heads.Single(h => h.name.StartsWith("West Overhead")).linkedStopPoint.name.StartsWith("East Approach"), "West overhead has wrong approach");
        foreach (var h in heads) { Activate(h); Need(h.redMesh.GetComponentInChildren<Renderer>().bounds.center.y > h.yellowMesh.GetComponentInChildren<Renderer>().bounds.center.y && h.yellowMesh.GetComponentInChildren<Renderer>().bounds.center.y > h.greenMesh.GetComponentInChildren<Renderer>().bounds.center.y, "Lens order incorrect"); }
        foreach (var p in points)
        {
            Activate(p); var a = p.GetComponent<TrafficLightAssessment>(); a.enabled = true;
            foreach (var q in points) q.SetSignal(q == p ? IntersectionStopPoint.SignalState.Green : IntersectionStopPoint.SignalState.Red);
            foreach (var h in heads) { var b = new MaterialPropertyBlock(); h.greenMesh.GetComponentInChildren<Renderer>().GetPropertyBlock(b, 0); Need((b.GetColor("_EmissionColor").maxColorComponent > 1) == (h.linkedStopPoint == p), "Visible head disagrees with controlling signal"); }
            MoveFront(p.StopLinePosition, p.transform.forward, -1, 2); a.Forget(player); a.AssessCrossing(player);
            int before = events; MoveFront(p.StopLinePosition, p.transform.forward, .3f, 2); a.AssessCrossing(player);
            Expect(before, DrivingSkill.TrafficLight, true, "Green crossing failed");
            p.SetSignal(IntersectionStopPoint.SignalState.Red); a.AssessCrossing(player); Need(events == before + 1, "Red after legal entry caused another penalty");
            MoveFront(p.StopLinePosition, p.transform.forward, -1, 2); a.Forget(player); a.AssessCrossing(player);
            before = events; MoveFront(p.StopLinePosition, p.transform.forward, .3f, 2); a.AssessCrossing(player);
            Expect(before, DrivingSkill.TrafficLight, false, "Red crossing passed");
            p.SetSignal(IntersectionStopPoint.SignalState.Green); MoveFront(p.StopLinePosition, p.transform.forward, -.5f, 10); a.Forget(player); a.AssessCrossing(player);
            p.SetSignal(IntersectionStopPoint.SignalState.Yellow); Need(a.MayCross(player), "Unsafe-to-stop yellow rejected");
            p.SetSignal(IntersectionStopPoint.SignalState.Green); MoveFront(p.StopLinePosition, p.transform.forward, -15, 2); a.Forget(player); a.AssessCrossing(player);
            p.SetSignal(IntersectionStopPoint.SignalState.Yellow); Need(!a.MayCross(player), "Safe-to-stop yellow accepted");
        }
        foreach (var c in All<IntersectionController>())
        {
            Need(c.wait == 8 && c.yellowDuration == 2 && c.pedestrianDuration == 8, "Shortened timings missing");
            var iterator = (IEnumerator)c.GetType().GetMethod("Cycle", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, null);
            foreach (var p in points) p.SetSignal(IntersectionStopPoint.SignalState.Red);
            iterator.MoveNext(); iterator.MoveNext(); Need(points.Count(p => p.signalState == IntersectionStopPoint.SignalState.Green) == 2, "Opposing approaches not paired");
            var green = points.Where(p => p.signalState == IntersectionStopPoint.SignalState.Green).ToArray(); Need(Vector3.Dot(green[0].transform.forward, green[1].transform.forward) < -.95f, "Conflicting approaches simultaneously green");
            iterator.MoveNext(); iterator.MoveNext(); Need(points.All(p => p.signalState == IntersectionStopPoint.SignalState.Red), "No all-red clearance");
        }
    }
    static void Pedestrians()
    {
        foreach (var e in All<RouteBYieldEncounter>().Where(x => x.skill == DrivingSkill.Crosswalk))
        {
            Activate(e);
            foreach (int mode in new[] { 0, 1, 2 })
            {
                e.enabled = false; e.enabled = true;
                var direction = e.activationDirection.normalized; var travel = (e.trafficEnd - e.trafficStart).normalized;
                MoveFront(e.conflictPoint - direction * 1.5f, direction, -1, 1);
                Send(e, "OnTriggerEnter", contact); Need(e.Triggered, "Crosswalk did not activate");
                Set(e, "elapsed", 10f); Set(e, "started", Enumerable.Repeat(true, e.priorityCars.Count).ToArray());
                foreach (var actor in e.priorityCars.Where(x => x)) { actor.gameObject.SetActive(mode != 2); var position = e.conflictPoint + travel * (mode == 1 ? 4.5f : 0); actor.position = position; actor.transform.position = position; }
                Set(e, "travelled", e.priorityCars.Select(x => Mathf.Max(0, Vector3.Dot((x ? x.position : e.trafficEnd) - e.trafficStart, travel))).ToArray());
                Physics.SyncTransforms(); int before = events; MoveFront(e.conflictPoint - direction * 1.5f, direction, .3f, 1); Send(e, "FixedUpdate");
                Expect(before, DrivingSkill.Crosswalk, mode != 0, e.name + (mode == 0 ? " allowed crossing an occupied lane" : mode == 1 ? " penalized a cleared lane without a forced stop" : " penalized despawned pedestrians"));
                if (mode == 2) Need(e.priorityCars.All(x => !x || !x.gameObject.activeSelf), "Despawned pedestrian was resurrected");
                Send(e, "FixedUpdate"); Need(events == before + 1, "Crosswalk duplicated score"); e.enabled = false;
            }
        }
    }
    static void Speeds()
    {
        var z = All<SchoolZone>().First(x => x.speedLimit == 20); Activate(z);
        foreach (int mode in new[] { 0, 1, 2 })
        {
            z.enabled = false; z.enabled = true; Send(z, "OnTriggerEnter", contact);
            for (int i = 0; i < 40; i++) { float speed = mode == 0 ? (i % 2 == 0 ? 20 : 21) : mode == 1 ? (i < 5 ? 24 : 20) : 25; body.linearVelocity = new Vector3(speed / 3.6f, 0, 0); player.carSpeed = 99; z.SampleSpeed(.1f); }
            int before = events; Send(z, "OnTriggerExit", contact); Expect(before, DrivingSkill.SchoolZone, mode != 2, "School-zone tolerance/grace incorrect for case " + mode);
        }
        var hud = All<DriveNavigationHUD>().First(); hud.player = player;
        body.linearVelocity = new Vector3(20.6f / 3.6f, 4, 0); player.carSpeed = 99; hud.Refresh(); Need(hud.SpeedText.text == "21", "HUD does not show measured horizontal km/h");
        body.linearVelocity = Vector3.zero; hud.Refresh(); Need(hud.SpeedText.text == "0", "HUD lags after stopping");
        Need(hud.SpeedPanel.sizeDelta.x >= 200 && hud.SpeedPanel.sizeDelta.y >= 104 && hud.SpeedText.fontSize >= 56, "Speedometer size unchanged");
        var speedBottom = -hud.SpeedPanel.anchoredPosition.y + hud.SpeedPanel.sizeDelta.y;
        var count = All<TMPro.TextMeshProUGUI>().First(x => x.name == "Mistake count").rectTransform;
        Need(-count.anchoredPosition.y - count.sizeDelta.y / 2 > speedBottom, "Larger speedometer overlaps violation counter");
    }
    static void Finish(bool passed) { SessionState.SetBool("AssessmentAccuracyTest", false); Time.timeScale = 1; EditorApplication.isPlaying = false; EditorApplication.delayCall += () => EditorApplication.Exit(passed ? 0 : 1); }
}
