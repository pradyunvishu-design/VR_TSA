using System;

namespace First180.Practice
{
    // Slots are the existing jobs in ScenarioRoutine.Crowd and VenueSeats.
    // A visit changes the adult in each job. No speaker is selected by patient ID.
    internal readonly struct SmallTalkPair
    {
        internal readonly int first, second;
        internal readonly float range;
        internal readonly Reply opening, answer;

        internal SmallTalkPair(int first, int second, float range, Reply opening, Reply answer)
        {
            this.first=first;
            this.second=second;
            this.range=range;
            this.opening=opening;
            this.answer=answer;
        }
    }

    internal static class SmallTalkLines
    {
        // The two east walkers only meet at their turn. Keep those lines short
        // enough for someone to answer before the other person moves on.
        static readonly SmallTalkPair[][] Rooms =
        {
            new SmallTalkPair[] // Switchback
            {
                new(9,11,4.32f, new Reply("ambient_cafe_second","On your second one?"),
                    new Reply("ambient_cafe_first","Still on my first.")),
                new(6,9,2.88f, new Reply("ambient_cafe_rolls","Smell the cinnamon?"),
                    new Reply("ambient_cafe_oven","Yeah, all the way outside.")),
                new(14,6,3.48f, new Reply("ambient_cafe_coffee","Is that the house blend?"),
                    new Reply("ambient_cafe_beans","Yeah. They just ground it.")),
                new(9,14,3.48f, new Reply("ambient_cafe_window","You got the sunny spot."),
                    new Reply("ambient_cafe_shade","Only till noon."))
            },
            new SmallTalkPair[] // Relay Hall
            {
                new(9,11,4.32f, new Reply("ambient_hall_seat","Save you a seat?"),
                    new Reply("ambient_hall_tray","Please. By the window.")),
                new(9,6,2.88f, new Reply("ambient_hall_grill","Long line at the grill?"),
                    new Reply("ambient_hall_queue","It moves pretty fast.")),
                new(14,13,2.42f, new Reply("ambient_hall_salad","How's the dressing?"),
                    new Reply("ambient_hall_lemon","Lemony. I like it.")),
                new(14,13,2.42f, new Reply("ambient_hall_train","What time's your train?"),
                    new Reply("ambient_hall_platform","I've got twenty minutes."))
            },
            new SmallTalkPair[] // Parcel Exchange
            {
                new(9,11,4.32f, new Reply("ambient_parcel_van","One more for the van?"),
                    new Reply("ambient_parcel_last","Last one, I think.")),
                new(6,9,2.88f, new Reply("ambient_parcel_label","Another tiny label."),
                    new Reply("ambient_parcel_print","Same printer as yesterday.")),
                new(7,8,1.92f, new Reply("ambient_parcel_bridge","Did you take the bridge?"),
                    new Reply("ambient_parcel_route","No, I came around the back.")),
                new(14,15,2.68f, new Reply("ambient_parcel_booking","Is that the noon pickup?"),
                    new Reply("ambient_parcel_slot","The one right after it."))
            },
            new SmallTalkPair[] // Fabrication
            {
                new(9,11,4.32f, new Reply("ambient_shop_fit","How's the grip?"),
                    new Reply("ambient_shop_handle","Better with the new handle.")),
                new(9,6,2.88f, new Reply("ambient_shop_set","New set of tools?"),
                    new Reply("ambient_shop_polish","Same ones. Cleaned them up.")),
                new(7,8,1.92f, new Reply("ambient_shop_finish","Same finish as last time?"),
                    new Reply("ambient_shop_gloss","A little less gloss.")),
                new(15,14,2.68f, new Reply("ambient_shop_drawing","This corner looks rounder."),
                    new Reply("ambient_shop_revision","Yeah, that's the new drawing."))
            },
            new SmallTalkPair[] // North Ridge
            {
                new(9,11,4.32f, new Reply("ambient_ridge_loop","Which loop did you take?"),
                    new Reply("ambient_ridge_route","Past the lookout.")),
                new(9,6,2.88f, new Reply("ambient_ridge_map","That map's seen better days."),
                    new Reply("ambient_ridge_fold","It never folds up right.")),
                new(10,13,2.84f, new Reply("ambient_ridge_view","How's the view up there?"),
                    new Reply("ambient_ridge_climb","Worth the climb.")),
                new(15,9,3.63f, new Reply("ambient_ridge_gust","Windy up top?"),
                    new Reply("ambient_ridge_hat","Nearly lost my hat."))
            }
        };

        internal static SmallTalkPair[] For(int venue) =>
            (uint)venue<Rooms.Length ? Rooms[venue] : Array.Empty<SmallTalkPair>();

        internal static Reply Concern(bool here, bool alternate) => here
            ? new Reply("ambient_witness_here","Hey, over here!")
            : alternate ? new Reply("ambient_witness_okay","Hey, are you all right?")
            : new Reply("ambient_witness_what","Oh, what happened?");
    }
}
