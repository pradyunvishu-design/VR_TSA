# PULSE adult first-aid review

**Practice prototype • December 2026 • Clinical approval pending**

This review covers the five U.S. scenarios at revision `8badf1a`. The baseline uses [14 action IDs][catalog] and a [simplified patient model][patient]. The recommendations below describe how to revise and test the simulation. They do not indicate that the changes have shipped or that a clinician has signed off.

Keep the learner in the role of a first-aid provider responding to an initially responsive adult. Limit each incident to one immediately threatened adult and clearly less urgent bystanders. The exercise does not teach multi-casualty triage, pediatric care, CPR technique, medication dosing or a real medical certification. For a real emergency, contact local emergency services and follow dispatcher instructions. All in-game calls must remain simulated.

## Practice implementation follow-up • 30 December 2026

The current build models the responder as wearing gloves on arrival. A held sweep checks the surroundings once the location has settled. On a selected responsive adult, permission comes from that person through a spoken answer or a nod. A fresh look at both the face and chest is required. A saved observation can inform a decision but never awards a new examination. After bleeding control the player also looks for fresh bleeding at the dressing. These actions draw on the shared first-aid guidance linked below. Only responsive adults are in scope. The current simulated patients are cooperative. Refusal, unwitnessed loss of capacity and other consent pathways still need expert design.

The 20-degree pointer sweep, 0.33 s focus windows, 3.2 m input range and ten-second memory are interaction tolerances for this game. They have no clinical meaning. The test measures what the user aimed at, not what they understood or whether a real hazard was clear. The emergency call can still be started independently of these checks. No live calls or personal medical records are used.

## Shared actions and stop conditions

| Action | What to simulate and score | Clinical basis |
| --- | --- | --- |
| `safety`, approach, inspect, consent | Assess hazards from a safe position. Wait for traffic or machinery to be made safe. Check responsiveness, breathing and severe bleeding. Ask permission when possible, respect refusal, and allow a nonverbal response. Use appropriate protective equipment. Avoid a required trip for supplies while urgent aid can safely begin. | [AHA / American Red Cross, 2024 §§4.1–4.5][firstaid] and [Red Cross, Checking an Injured or Ill Person][steps] |
| Prioritize and identify | Use observable threats such as severe breathing difficulty or uncontrolled bleeding to distinguish the urgent patient from someone with a minor scrape. Ask a witness for facts. Allow care while the learner formulates a diagnosis. Score identification separately, without requiring a diagnostic menu before aid. | [2024 §§4.2–4.3][firstaid]. The simplified priority comparison applies only to the cases here. |
| `call`, request equipment | Accept an early simulated 911 call, a direct request to a specific bystander, or a speakerphone call while caring. Confirm responsibility. Track activation separately from fetching equipment. A spoken request and a manual equivalent count once. Model location, callback details and observed symptoms without collecting real personal information. | [2024 §§4.2–4.3 and 5.1][firstaid] and [National 911 Program, Calling 911][dispatch] |
| `monitor`, reassess, hand over | Stay if safe, reassure, reassess breathing and responsiveness, and check the case-specific response below. Continue necessary care until relieved. Share the event, changes, intervention and timing. Monitor is an observation, never an automatic cure. | [2024 §5.1][firstaid] and [Red Cross, Giving First Aid Care for shock][shock] |
| Stop a responsive-adult branch | If the scene becomes unsafe, stop unsafe contact. If responsiveness is lost, end the scored responsive pathway and transition to simulated dispatcher or EMS support. Absent or abnormal breathing, including only gasps, requires the cardiac-arrest response with emergency activation, CPR and AED access. In severe choking, start the unresponsive choking response with compressions. Normal breathing alone does not indicate a need for compressions. | [AHA adult BLS, 2025 §§6.1–6.2 and 10.2][bls], [Red Cross first aid steps][steps] and [2024 §5.1][firstaid] |

## 1. Café • suspected anaphylaxis

After eating, lip swelling and noisy or difficult breathing are meaningful cues. Hives support suspicion. Avoid making a visible rash, a known trigger or a spoken diagnosis prerequisites. Support the position most comfortable for breathing and watch for shock. See [2024 §§5.1, 5.2 and 6.5][firstaid], [World Allergy Organization, diagnostic criteria][wao] and [Red Cross, General Care for Severe Allergic Reaction][allergy].

- **`epinephrine`**. Make the patient’s prescribed device readily accessible. Support immediate self-use when the person is able. Offer help when needed within the responder’s training and applicable local rules. Activate EMS promptly, including after apparent improvement. Never require waiting for a witness to return before using an available device. [2024 §6.5, recommendations 1–4][firstaid]
- **Device handling**. For the specific U.S. EpiPen-style simulation, verify the device with the patient. Model a needle-free trainer. Keep fingers away from the orange end, remove the blue safety top straight up, press the orange end firmly against the middle of the outer thigh, and hold for three seconds after activation. Lift away straight and check that the guard extended. Give an audible and visible activation cue. The physical trainer contains no medicine. Follow its own practice reset procedure separately from the single-use emergency device. [Manufacturer instructions, steps 1–3][epipen] and [DailyMed, EpiPen Trainer, Using the Trainer, steps 1–4][trainer]
- **Reassessment**. Improvement is possible, never guaranteed. Persisting or recurring symptoms require ongoing emergency care. End the exercise at handoff. Do not invent a repeat-dose timer or make site massage a scored action. The [Red Cross medication section][allergy] includes massage, while the selected [manufacturer sequence][epipen] does not. A qualified instructor must reconcile local teaching and the exact device before expanding this branch.

## 2. Dining hall • severe airway obstruction

| Observation or action | Expected response |
| --- | --- |
| Effective cough or speech | Encourage coughing and observe for deterioration. Do not score back blows or thrusts as appropriate for mild obstruction. |
| Severe obstruction in a responsive adult | Weak or absent cough, inability to speak or inability to breathe calls for emergency activation and prompt care. Do not require a verbal answer from this patient. |
| `backblows` and `thrusts` | Support the person leaning forward and target between the shoulder blades with the heel of the hand. Give up to five distinct blows. If still severely obstructed, model up to five distinct inward-and-upward abdominal thrusts above the navel from behind. Repeat cycles only while severe obstruction persists and the person remains responsive. Stop immediately if relieved, then monitor until help arrives. |
| Special circumstances and loss of responsiveness | Keep this case to a nonpregnant adult whose abdomen can be encircled. Late pregnancy or inability to encircle requires the chest-thrust alternative under AHA guidance. End the responsive sequence if the person becomes unresponsive. Follow the BLS pathway, beginning CPR with compressions. During airway opening, remove only a visible object. Never model a blind finger sweep. |

Use the [2025 AHA adult obstruction algorithm, p. 1][obstruction], [adult BLS §§10.1–10.3][bls] and [Red Cross, General Care and Choking FAQs][choking]. The Red Cross pregnancy wording is broader than the AHA algorithm. Keep pregnancy variants outside the assessment until a reviewer selects the protocol. VR input should use controlled gestures or an accessible alternative. Never require a real blow, thrust or physical contact with another person.

## 3. Service road • life-threatening forearm bleeding

- **`pressure`**. Once safe, identify continuous heavy bleeding and apply firm direct pressure at the wound using a dressing or available barrier. Keep pressure while help and equipment are obtained. A safe handoff or maintained pressure must be represented if the learner changes tools. If bleeding stops, secure the dressing and watch for recurrence. The simulated hold duration is an input aid, never a medical time limit. [Red Cross, Applying Direct Pressure and FAQs][bleeding] and [2024 §9.1][firstaid]
- **`tourniquet`**. For the scripted life-threatening arm bleed that continues, use a commercial training tourniquet promptly according to its instructions. For this visible wound, place it about 2–3 inches toward the torso, clear of the wound and joints. If that lands on a joint, use the area above the joint toward the torso. Tighten until bleeding stops, secure and record the time for EMS. A fixed upper-arm target cannot substitute for wound-relative assessment. If bleeding persists after full tightening, escalate to further trained care. The Red Cross describes a second tourniquet above the first. Keep that branch out of the score until it is modeled and reviewed. [Red Cross, How to Apply a Tourniquet][tq] and [MedlinePlus, When to Use a Tourniquet][medbleed]
- **`loosen` and `monitor`**. Do not loosen or remove the applied tourniquet while awaiting EMS. Watch for renewed bleeding, changes in breathing or responsiveness and signs of shock. Maintain warmth. Avoid compulsory limb or leg elevation after trauma. [Red Cross, tourniquet guidance][tq], [shock care][shock] and [2024 §5.2][firstaid]

## 4. Workshop • complete traumatic forearm amputation

Apply the same urgent `call`, `pressure`, `tourniquet` and `monitor` rules as the road case after machinery is safe. Protect life first. Do not require leaving an actively bleeding patient or entering a hazard to retrieve a part.

**`preserve`** applies to a completely detached part that is safely available. Delegate retrieval if possible. Wrap it in a clean damp cloth, seal it in a waterproof bag and cool the sealed bag externally without freezing. Avoid direct contact between tissue and ice or water, and never use dry ice. Send the part with the patient. If cooling is unavailable, protect it from heat. Do not attempt reattachment or convert a partial injury into this pathway. Missing or inaccessible tissue must not prevent lifesaving care or handoff. [MedlinePlus, Traumatic amputation, First Aid and Do Not][amputation]

## 5. Alpine trail • suspected finger frostbite

- **`safety`, `call`, `shelter`**. Assess the whole person first. New confusion, declining alertness or loss of shivering during ongoing cold exposure warrants emergency escalation. Prioritize core rewarming in moderate or severe hypothermia. Move out of wind and cold, replace wet clothing, insulate and remove constricting items if possible. Seek prompt medical assessment. A simulated rescue call is appropriate to this remote setting. Avoid teaching that every mild cold finger requires an ambulance before shelter. [2024 §§7.7–7.8][firstaid] and [Red Cross, General Care for Hypothermia][hypothermia]
- **`protect`**. Make refreezing risk observable. If evacuation will expose the hand to freezing again, avoid deliberate field thawing and protect it from injury. If further freezing is prevented, prompt rewarming is appropriate. The joint guideline prefers clean water at 37–40 °C (99–104 °F), with warm room air or the person’s own warm skin as alternatives when immersion is unavailable. Use loose, dry, bulky clean dressings with gauze between fingers and leave blisters intact. [2024 §7.8, recommendations 1–8 and 10][firstaid] and [Red Cross, General Care and Frostbite FAQs][frostbite]
- **`rub`, direct heat and `monitor`**. Block rubbing and heaters against numb tissue. Continue warmth and whole-person reassessment. Do not score a rapid return to normal skin or sensation. The Red Cross FAQ and main care section give slightly different water temperatures. Use the joint guideline above as the reference pending review. [CDC, Preventing Frostbite][cdc] and [Red Cross frostbite guidance][frostbite]

## Cross-case scoring and clinical sign-off

| Baseline finding | Required review and acceptance check |
| --- | --- |
| [Encounter][encounter] checks a strict action order after selection and diagnosis. | Test a bystander calling while the learner begins urgent care. Do not penalize safe concurrency, a repeat acknowledgment, an unrecognized utterance, or a control slip as if it harmed a patient. Preserve separate recognition, treatment quality and elapsed-time measures. |
| `water` means offering a drink. The baseline flags it as critical in every case. | A drink cannot relieve an obstructed airway or replace epinephrine. Avoid oral intake in [shock][shock] or [breathing difficulty during anaphylaxis][medana]. An alert person with cold stress who can swallow safely is different. The [joint guideline §7.7, recommendation 5][firstaid] supports high-calorie oral intake in that setting. Separate drinking from controlled frostbite immersion. Review penalties by context. |
| [Tool builder][tools] assigns two seconds to the injector, three to each choking action and four to pressure. [Room variants][room] can omit thrusts or a tourniquet. | For the specified device, synchronize the three-second hold with activation. Show individual actions or explicitly label an abbreviated sequence. Test early clearance, persistent obstruction, controlled bleeding and renewed bleeding. Do not reveal a future outcome at initial inspection. Check anatomical alignment across every eligible adult model. |
| [PatientManager][patient] uses uniform stability penalties, immediate airway recovery, and guaranteed stabilization on monitoring. | Model observed trends separately from action completion. A secured dressing does not reverse blood loss. Entering shelter does not instantly thaw tissue. A game timer, heartbeat rhythm or normalized score cannot establish prognosis. Use an explicit change in response, breathing or bleeding before showing improvement. End or escalate unsupported deterioration. |

**Review gate.** Have a qualified first-aid instructor or clinician verify each adult case, its contraindications, local medication-assistance rules, gesture placement, accessible alternatives, deterioration cues and debrief wording against the exact simulation revision. Record reviewer, credentials, date, build ID, decisions and open questions. Keep the result clearly labeled as an in-simulation assessment. A high score alone does not establish real-world competence.

[catalog]: ../../../New%20Unity%20Project/Assets/Practice/Scripts/ScenarioCatalog.cs
[patient]: ../../../New%20Unity%20Project/Assets/Practice/Scripts/PatientManager.cs
[encounter]: ../../../New%20Unity%20Project/Assets/Practice/Scripts/Encounter.cs
[room]: ../../../New%20Unity%20Project/Assets/Practice/Scripts/PracticeRoom.cs
[tools]: ../../../New%20Unity%20Project/Assets/Practice/Editor/PracticeSystemsBuilder.cs
[firstaid]: https://cpr.heart.org/en/resuscitation-science/2024-first-aid-guidelines
[steps]: https://www.redcross.org/take-a-class/first-aid/performing-first-aid/first-aid-steps
[dispatch]: https://www.911.gov/calling-911/
[shock]: https://www.redcross.org/take-a-class/resources/learn-first-aid/shock
[bls]: https://cpr.heart.org/en/resuscitation-science/cpr-and-ecc-guidelines/adult-basic-life-support
[allergy]: https://www.redcross.org/take-a-class/resources/learn-first-aid/allergic-reaction-anaphylaxis
[wao]: https://pmc.ncbi.nlm.nih.gov/articles/PMC7607509/
[medana]: https://medlineplus.gov/ency/article/000844.htm
[epipen]: https://www.epipen.com/epipen-for-anaphylaxis/using-your-epipen
[trainer]: https://dailymed.nlm.nih.gov/dailymed/drugInfo.cfm?setid=7560c201-9246-487c-a13b-6295db04274a
[obstruction]: https://cpr.heart.org/-/media/CPR-Files/CPR-Guidelines-Files/2025-Algorithms/Algorithm-BLS-Adult-FBAO-250630.pdf?sc_lang=en
[choking]: https://www.redcross.org/take-a-class/resources/learn-first-aid/adult-child-choking
[bleeding]: https://www.redcross.org/take-a-class/resources/learn-first-aid/bleeding-life-threatening-external
[tq]: https://www.redcross.org/take-a-class/resources/articles/how-to-apply-a-tourniquet
[medbleed]: https://medlineplus.gov/ency/article/000045.htm
[amputation]: https://medlineplus.gov/ency/article/000006.htm
[hypothermia]: https://www.redcross.org/take-a-class/resources/learn-first-aid/hypothermia
[frostbite]: https://www.redcross.org/take-a-class/resources/learn-first-aid/frostbite
[cdc]: https://www.cdc.gov/winter-weather/prevention/preventing-frostbite.html
