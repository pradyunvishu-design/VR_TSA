#!/usr/bin/env python3
"""Offline gameplay geometry review. Reimport practice FBXs and exercise the real C# selector."""
import sys

sys.dont_write_bytecode = True
from sample import dimensions, sample
from PressureFit.check import require_runtime
from direct import report
from picking import PRACTICE, patient
from check_scenes import require
from traces import bend, verify


def model_checks():
    require_runtime()
    for path,signatures in {
        "PracticePlayer.cs": ("-65,82", "KeyCode.F"),
        "Cast/PulseCastActor.Clinical.cs": (".062f * standingHeight", ".052f * standingHeight",
                                             ".085f * standingHeight", ".089f * standingHeight"),
        "Cast/PulseCastActor.Airway.cs": (".083f * standingHeight","SmoothStep(0f,1f,DinerBend)"),
        "Care/TreatmentManager.Contacts.cs": (".142f : .113f",".0125f",".084f+.028f*depth"),
        "Care/TreatmentManager.Airway.cs": (".24f : .265f","depth > -.24f","Mathf.Abs(across)<.149f"),
        "Care/InjectorPractice.cs": ("dot >= .85f",),
        "FieldKit/TreatmentManager.Kits.cs": ("new Vector3(.85f", ".65f)", "where, 180f"),
        "Hands/ResponderHand.cs": ("const float Reach = .052f", "AngleAxis(-90, Vector3.right)"),
    }.items():
        text = (PRACTICE / "Scripts" / path).read_text(encoding="utf-8-sig")
        for item in signatures:
            require(item in text,"Revisit "+path+" and check "+item)


if __name__=="__main__":
    model_checks()
    layouts = [patient(i) for i in range(5)]
    measures = dimensions()
    scenes = [list(sample(i)) for i in range(5)]
    print("Dressed poses",sum(map(len,scenes)))
    verify(scenes,layouts)
    bend(scenes[1],layouts[1])
    report(scenes,layouts,measures)
