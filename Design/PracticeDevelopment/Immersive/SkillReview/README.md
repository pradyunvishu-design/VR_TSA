# PULSE • Treatment challenges

Unity 6000.5.10f1 on macOS · 1 January 2027 UTC · AI-assisted practice branch

Open TrainingHub. Press **H** for the Training record or walk to a window. Choose a patient, move within reach and use the tray on the left. **Back to room** restores the wider view. The independent cases require equipment from the room or an opened response kit. ROOK and the green targets only appear in Training.

Use **E** or click to pick up equipment, **F** to use it, **R** for the secondary action and **Q** to put it down. **C** opens conversation and **T** opens the simulated phone. In VR, aim at a tray slot and hold the grip. Use the trigger for the tool. The optional desktop overview yields to movement. The headset keeps control of the view in VR.

Open **H → CPR practice** for a 30-second round. Use Space or a click, or choose trigger taps or a virtual down-and-return motion on controllers. Use one method throughout the round. Keep clear of people and surfaces. This measures timing only. It cannot assess depth, force, recoil or CPR competence.

**How scoring works**
The original case rules decide mastery. All five perfect Training scores unlock Certification. Precision averages the percentages of measured tasks, giving the same weight to each. Holds measure time inside the band. Separate actions measure clean attempts. Stars begin at 60%, 80% and 95%. Personal bests are separated by case, mode and input method. The CPR exercise has its own record.

**How to read these captures**
These are actual Unity Editor Game views from scripted visits. The controller and CPR inputs were simulated. The independent room captures use isolated test visits, so several headers say Case 1 of 5. The final assessment uses a separate full run. Scores describe simulator behavior. They confer no medical qualification.

[Watch the alignment marker move](Steady.mp4) · 61 Game view captures at 30 frames per second. The silent clip shows the first two seconds of the simulated hold. Capture timing is independent of rendering performance.

## 1 • Café and scoring

### 01 • Café before the change

The baseline at c0d945e shows the same simulated trainer action before focused care was added.

![Café before the change](01-00-baseline.jpg)

### 02 • Aim drifts

The alignment marker is left of the two green boundaries. The trainer still has valid contact and its ring keeps advancing.

![Aim drifts](02-offset.jpg)

### 03 • Aim returns to the band

The white marker is back inside the bracket. Contact time and alignment have separate readouts.

![Aim returns to the band](03-train0-device.jpg)

### 04 • Two scores, one case

The scripted visit earned 100% for the case and 75% precision. Only the case score unlocks mastery.

![Two scores, one case](04-train0-result.jpg)

## 2 • Focus and equipment

### 05 • Supplies at the bedside

The left tray offers the room’s available equipment. The personal device stays in its owner’s pouch.

![Supplies at the bedside](05-train0-tray.jpg)

### 06 • Controller layout

A simulated ray touched the world-space supply panel and a simulated right grip took the gloves. This is a Game view of the spatial interface.

![Controller layout](06-tray-spatial.jpg)

### 07 • Back to room

The tray retracts. The current selection and record stay in the same visit.

![Back to room](07-train0-back.jpg)

### 08 • Before delivery

Certification begins with no shared supplies staged on the tray. The player can still use the phone.

![Before delivery](08-exam2-tray.jpg)

### 09 • Delivered and closed

A helper brought a response case. Closed stock is still inaccessible.

![Delivered and closed](09-case-shut.jpg)

### 10 • Equipment available

Opening the case exposes the stock in reach. Both interfaces refer to the same objects.

![Equipment available](10-case-open.jpg)

### 11 • Café in Certification

Only the input reading remains. No target range, stars or ROOK directions are shown.

![Café in Certification](11-exam0-device.jpg)

## 3 • Relay Hall

### 12 • Relay Hall • stance correction

The player is facing the diner. ROOK asks for a change of position before bracing. No gesture is credited.

![Relay Hall • stance correction](12-correct-airway.jpg)

### 13 • Relay Hall • release

The downward chevrons mark a single gesture. The release cue clears before another gesture can register.

![Relay Hall • release](13-train1-backblows.jpg)

### 14 • Relay Hall • direction

The chevrons change direction for the other action. There is no beat or advance count of required gestures.

![Relay Hall • direction](14-train1-thrusts.jpg)

### 15 • Relay Hall • independent

The same action produces a neutral movement reading, with no suggested next step.

![Relay Hall • independent](15-exam1-backblows.jpg)

## 4 • Parcel Exchange

### 16 • Parcel Exchange • contact

The trace records simulated pad contact over time. No force is measured.

![Parcel Exchange • contact](16-train2-pressure.jpg)

### 17 • Parcel Exchange • interrupted contact

An early release causes a visible drop in the line. The feedback identifies the interruption.

![Parcel Exchange • interrupted contact](17-correct-pad.jpg)

### 18 • Parcel Exchange • turn

The bar rotates with the simulated rod. The ring follows progress through the existing mechanism.

![Parcel Exchange • turn](18-train2-tourniquet.jpg)

### 19 • Parcel Exchange • independent

The assessment meter omits the trace and coaching. The elapsed case still counts against the clock.

![Parcel Exchange • independent](19-exam2-pressure.jpg)

## 5 • Fabrication Workshop

### 20 • Workshop • incorrect order

An attempt to seal first leaves the wrapping step incomplete. The simulator asks the player to correct the order.

![Workshop • incorrect order](20-correct-pack.jpg)

### 21 • Fabrication Workshop • packing

The lid, separate compartments and package remain on the workbench. The small diagram records completed handling steps.

![Fabrication Workshop • packing](21-train3-preserve.jpg)

### 22 • Workshop • consequence

Even with 95% precision the case ends at 89%. A placement error prevents mastery.

![Workshop • consequence](22-order.jpg)

### 23 • Fabrication Workshop • independent

The bench is unchanged. No packing checklist or highlighted band is visible.

![Fabrication Workshop • independent](23-exam3-preserve.jpg)

## 6 • North Ridge

### 24 • North Ridge • lost grip

Releasing a fold early triggers a new attempt. The learner can restart the movement.

![North Ridge • lost grip](24-correct-wrap.jpg)

### 25 • North Ridge • spread

The first layer is open. The player is still outside on the trail with the selected hiker.

![North Ridge • spread](25-train4-shelter.jpg)

### 26 • North Ridge • placement

Stacked marks follow the protective layers. The hand stays visible above the instrument.

![North Ridge • placement](26-train4-protect.jpg)

### 27 • North Ridge • retry

Completing the retry preserves 100% care. The slip reduces precision to 83%.

![North Ridge • retry](27-slipped.jpg)

### 28 • North Ridge • independent

The learner sees their placement reading without a target or recommended next step.

![North Ridge • independent](28-exam4-protect.jpg)

## 7 • CPR practice

### 29 • Training record

CPR practice is a separate entry. The five scenarios remain the only requirements for Certification.

![Training record](29-cpr-entry.jpg)

### 30 • Round setup

This separate drill offers an optional click track and a timed round.

![Round setup](30-cpr-start.jpg)

### 31 • Timing preview

Scripted intervals at 110 per minute drive the needle, timer and history graph.

![Timing preview](31-cpr-play.jpg)

### 32 • Rhythm summary

The test preview reports 54 intervals in range. It cannot measure physical compression quality.

![Rhythm summary](32-cpr-result.jpg)

### 33 • Return to the gallery

Closing the drill returns to the five-case record with the same five mastered results.

![Return to the gallery](33-return.jpg)

## 8 • Integrated review

### 34 • Café • wrong placement

The required step has not advanced. ROOK explains what the learner should change.

![Café • wrong placement](34-training-correction.jpg)

### 35 • Five-case review

The completed automated assessment separates technique in the Skill column from the case Score.

![Five-case review](35-analytics.jpg)

### 36 • Timeout review

The timed-out run leaves a failed assessment available for review. A dash indicates an unmeasured skill.

![Timeout review](36-failed-certification.jpg)
