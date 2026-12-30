"""Recording notes for spoken text extracted directly from the runtime C#."""
from dataclasses import dataclass

ROOMS=("Switchback Coffee","Relay Hall","Parcel Exchange","Fabrication Workshop","North Ridge")
ALL="01234"
HOLD="Dormant. Do not record."
READY="To record"
BACKUP="Fallback. To record."
MIC="Stand at a consistent mic distance. Leave a clean tail."
PARTNER="Have a partner read the other turn off mic. Export this voice alone."
PROMPT="Listen to the question off mic. Start the answer without repeating it."
EASY="Use timing to play discomfort while breathing normally."
CALL="Use a prop phone in a quiet room. Do not place a real call."
MOVE="Record standing still. Let the game supply the footsteps and distance."
RECALL="Recall one detail at a time. Leave a short pause between thoughts."
HELPER="Assigned adult bystander"
LEAD="Primary patient"
SECOND="Other adult being checked"
WITNESS="Adult witness"
BOTH="Primary or other adult being checked"


@dataclass(frozen=True)
class Note:
    rooms: str
    role: str
    description: str
    trigger: str
    direction: str
    recording: str
    priority: str
    status: str


def notes(ambient):
    out={}
    def cue(keys,role,what,when,how,tip=MIC,priority="P1",rooms=ALL,status=READY):
        for key in keys.split():
            if key in out:
                raise ValueError(f"Repeated direction for {key}")
            out[key]=Note(rooms,role,what,when,how,tip,priority,status)

    cue("dialing_a dialing_b",HELPER,"Accept the call request.",
        "The adult accepts the simulated emergency call. The visit and exchange count select A or B.",
        "Quick agreement, then focus on the phone. Keep each word clear.",CALL,"P0")
    cue("called",HELPER,"Report a successful connection.",
        "The assigned simulated call connects and the previous response has ended. Caller remains in range.",
        "Turn back to the responder. Let the second sentence reassure them.",CALL,"P0")
    cue("fetch_a fetch_b",HELPER,"Acknowledge the kit request.",
        "A mobile adult accepts the kit route. The visit and exchange count select A or B.",
        "Sound certain about the errand. Keep the ending light and quick.",MOVE,"P0")
    cue("brought",HELPER,"Announce the kit's arrival.",
        "The handoff succeeds, the helper is nearby and the channel is free.",
        "Keep the handoff quiet and matter-of-fact.",MOVE,"P0")
    cue("fetch_failed",HELPER,"Report a delivery that did not work.",
        "A kit task fails or is cancelled and the helper can be heard.",
        "Disappointed but clear. Deliver it in one thought.",MOVE)
    cue("meet",HELPER,"Agree to meet the incoming team.",
        "A mobile witness accepts the route to the entrance.",
        "Decisive, as if already looking toward the door.",MOVE)
    cue("space",HELPER,"Acknowledge a request to make room.",
        "An eligible witness accepts the space request.",
        "Begin to one person, then include the people beside you.",MOVE)
    cue("busy",WITNESS,"Decline a second task.",
        "A requested person is already occupied and cannot accept the new task.",
        "A little distracted. Keep the first word friendly.",PROMPT)
    cue("no_route",WITNESS,"Report that a route is unavailable.",
        "A possible assignment cannot start or a helper fails to reach the entrance.",
        "Report a practical obstacle without blaming the listener.",MOVE)
    cue("cant_help",WITNESS,"Decline an unavailable assignment.",
        "An addressed adult is ineligible or cannot leave their post.",
        "A brief apologetic beat before the refusal.",PROMPT)
    cue("call_failed",HELPER,"Unused unsuccessful-call reply.",
        "No current spoken dispatch. The failed-call branch sends a status message.",
        "If reactivated, keep it plain and concerned.","Wait for a confirmed spoken trigger.","Hold",status=HOLD)
    cue("space_failed",HELPER,"Unused unsuccessful space-request reply.",
        "No current failure callback for the timed space request.",
        "If reactivated, sound constrained by the space.","Wait for a confirmed spoken trigger.","Hold",status=HOLD)

    cue("heard",WITNESS,"Give an account based on sound alone.",
        "Asked what happened after hearing the event without seeing its onset.",
        "Emphasize the limit of what you know. No guessing.",RECALL)
    cue("missed",WITNESS,"Explain missing the event.",
        "Asked for an account without seeing or hearing the onset.",
        "Sound candid and slightly caught off guard.",RECALL)
    for id,prefix,subject,a,b in (
        (0,"coffee","a change in a customer's appearance or breathing",
         "It surprised you. Put the emphasis on what changed.",
         "Let a small pause divide the ordinary moment from the change."),
        (1,"hall","a diner going quiet",
         "Describe what you saw, then the sound you expected.",
         "Slow slightly at the end. No imitation of coughing."),
        (2,"road","the person's sleeve or arm by the parcels",
         "Quick first thought. Give the next detail more room.",
         "Orient the listener with the final phrase."),
        (3,"shop","an injury near the stopped equipment",
         "Give two short observations. Avoid dramatizing the injury.",
         "Recall two events occurring almost together."),
        (4,"ridge","a hiker's hands in the cold",
         "Speak as a walker recalling a small detail.",
         "Concern builds on the last sentence. Keep the voice steady."),
    ):
        for suffix,mood in (("a",a),("b",b)):
            cue(f"{prefix}_saw_{suffix}",WITNESS,f"Report seeing {subject}.",
                "The responder asks a witness who saw the onset. The visit and exchange count select A or B.",
                mood,RECALL,"P0",str(id))

    cue("okay","Adult before onset or adult witness","Give a routine response.",
        "A person is addressed before the event, or a witness answers a general check afterward.",
        "Neutral and conversational enough for both moments.",PROMPT)
    cue("thanks","Adult witness, other adult or recovering patient","Answer reassurance.",
        "The responder offers reassurance to a witness, another adult or the primary patient in Holding.",
        "Grateful, low key. Keep it usable by someone who is not injured.",PROMPT)
    cue("unsure",WITNESS,"Admit not knowing someone else's history.",
        "A witness is asked about medicine or allergies.","Genuinely unsure. Let the last word fall.",PROMPT)
    cue("yes_check",SECOND,"Give permission for a check.","An adult other than the primary patient is asked for consent.",
        "Relaxed agreement. A small pause after the opening word.",PROMPT)
    cue("no",SECOND,"Answer the choking question.","The responder asks another adult whether they are choking.",
        "One short, clear answer.",PROMPT)
    cue("breathing_fine",BOTH,"Report comfortable breathing.",
        "Asked about breathing as a secondary adult anywhere or as the responsive primary hiker.",
        "Speak normally. Keep the reassurance understated.",PROMPT)
    cue("no_history",BOTH,"Report no known history.",
        "Another adult is asked about allergies or medication, or a speaking primary patient is asked outside the café.",
        "A natural pause to remember. Keep the voice neutral across rooms.",PROMPT)
    cue("hear",BOTH,"Confirm hearing the responder.",
        "Response check of another adult or a speaking primary patient except before Holding in the café.",
        "Direct and clear. No injury-specific sound in this shared line.",PROMPT,"P0")
    cue("scrape",SECOND,"Describe the scripted minor injury.",
        "Pain or account question to the adult with the secondary scrape.",
        "Brush it off gently while acknowledging the cut.",PROMPT)
    cue("shaken",SECOND,"Answer as someone who was startled.",
        "Pain or account question to the other adult without the scrape.",
        "A surprised start, easing into a calmer finish.",PROMPT)
    cue("yes_help",LEAD,"Give spoken permission.","Consent request while a spoken patient response is possible.",
        "Two short words. Let the second sound more personal.",PROMPT,"P0")

    def patient(key,rooms,what,when,how,priority="P0",status=READY):
        cue(key,LEAD,what,when,how,EASY,priority,rooms,status)
    patient("short_yes","0","Respond briefly.","Café response check before Holding.","A single quiet answer.")
    patient("nuts","0","Name the allergy.","The responder asks about allergies.","Make the two words distinct.")
    patient("medication","0","Identify the personal item.","Asked about medication with the bound device still in its pouch.",
        "Two separate thoughts. Keep the location clear.")
    patient("in_hand","0","Recognize the item.","Asked about medication while the responder holds the device.",
        "Recognition and a little relief.","P1")
    patient("used","0","Recognize the used device.","Asked after activation or recorded use.",
        "Keep the answer matter-of-fact.","P1")
    patient("injector","0","Give the general medication answer.",
        "Asked about medication when no location, held or used device state is available.",
        "Quiet certainty. No emphasis on a location.","P2",BACKUP)
    patient("air","0","Describe breathing difficulty.","Asked about breathing before Holding.",
        "Use a small pause after the first words. Do not force a breath.")
    patient("tight","0","Describe throat discomfort.","Pain or account question before Holding.",
        "Soft, concerned and specific.")
    patient("easier","0","Describe a change in breathing.","Breathing question during Holding.",
        "Allow the tone to soften without sounding fully recovered.","P1")
    patient("lips","0","Describe remaining soreness.","Pain or account question during Holding.",
        "Mild lingering discomfort.","P1")
    patient("clear","1","Give a first clear answer.","Breathing or choking question after speech returns.",
        "Quiet surprise at being able to answer. No cough.")
    patient("sore","1","Report throat discomfort.","Pain or account question after speech returns.",
        "Tired but intelligible. Use an easy voice.","P1")
    patient("shallow","23","Report faster breathing.","Breathing question before Holding in either injury setting.",
        "A quick thought, spoken with a comfortable breath.")
    patient("hear_breath","23","Report being able to breathe.","Breathing question during Holding in either injury setting.",
        "Steadier and quieter. No exaggerated relief.","P1")
    patient("arm_pain","2","Describe pain after the parcel incident.","Pain or account question to the responsive adult.",
        "Brief first phrase, then a more vulnerable answer.")
    patient("forearm","3","Describe distress in the workshop.","Pain or account question to the responsive adult.",
        "A short hesitation at the ellipsis. No screaming.")
    patient("numb","4","Describe the sensation in the fingers.","Pain or account question to the responsive hiker.",
        "Worried and searching for words. Use ordinary speech.")

    for key,venue,role,partner,second in ambient:
        turn="Answer" if second else "Start"
        when=(f"Answer the {partner} after their line clears and both people remain available." if second else
              f"Start a short exchange with the {partner} during ordinary activity.")
        cue(key,role.capitalize(),f"{turn} a local conversation.",when,
            LOCAL[key.removeprefix("ambient_")],PARTNER,"P2",str(venue))
    for key,mood in (
        ("here","Project toward the nearby responder, without shouting."),
        ("okay","Address the person gently, checking for a response."),
        ("what","Brief, surprised concern. Leave the end open."),
    ):
        trigger="Certification only. An available eyewitness reacts before the responder recognizes the event."
        if key=="here":
            trigger="Certification call variation. The eyewitness is beside the person and faces the responder."
        cue("ambient_witness_"+key,WITNESS,"React once after the initial sound.",trigger,mood,MIC,"P1")
    return out


LOCAL={
    "cafe_second":"Curious, with a hint of teasing.",
    "cafe_first":"A small smile in the answer.",
    "cafe_rolls":"Notice the smell mid-step.",
    "cafe_oven":"Answer as someone who noticed it on arrival.",
    "cafe_coffee":"Casual curiosity across the table.",
    "cafe_beans":"Matter-of-fact, as if carrying a cup past the table.",
    "cafe_window":"A friendly remark to someone already seated.",
    "cafe_shade":"Dry amusement. Keep it brief.",
    "hall_seat":"Offer to save a place while passing.",
    "hall_tray":"Grateful, then add the preference.",
    "hall_grill":"Checking the queue before deciding.",
    "hall_queue":"An easy, reassuring reply.",
    "hall_salad":"Ask a friend across the table.",
    "hall_lemon":"Consider the taste for a beat. Smile slightly.",
    "hall_train":"Curious about a friend's travel plans.",
    "hall_platform":"Relaxed. There is time to finish lunch.",
    "parcel_van":"Check the next load with a coworker.",
    "parcel_last":"A little uncertainty on the final words.",
    "parcel_label":"Mild frustration at small print.",
    "parcel_print":"A familiar problem. No real annoyance.",
    "parcel_bridge":"Interested in the driver's journey.",
    "parcel_route":"A quick correction between coworkers.",
    "parcel_booking":"Confirm the time without calling out an announcement.",
    "parcel_slot":"Clarify a detail at the desk.",
    "shop_fit":"Ask how the tool feels in a colleague's hand.",
    "shop_handle":"Quiet approval of the change.",
    "shop_set":"Brief curiosity as a coworker passes.",
    "shop_polish":"Modest pride after cleaning up.",
    "shop_finish":"Confirm a familiar detail with a visitor.",
    "shop_gloss":"Emphasize the small difference.",
    "shop_drawing":"Notice a subtle change on paper.",
    "shop_revision":"Explain the difference to a desk neighbour.",
    "ridge_loop":"Ask another walker about their route.",
    "ridge_route":"Answer while looking up from the map.",
    "ridge_map":"A friendly tease about a worn map.",
    "ridge_fold":"Shared amusement at a familiar annoyance.",
    "ridge_view":"Ask the walker resting by the lookout.",
    "ridge_climb":"Quiet appreciation of the scenery.",
    "ridge_gust":"Ask a passer-by about the summit.",
    "ridge_hat":"A slight laugh in the voice, without adding words.",
}
