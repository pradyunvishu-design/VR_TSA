"""Reviewed provenance. Every emitted path is an explicit public project-relative name.

Never derive display names, credits, URLs, licence claims or filenames from free-form
asset data, user directories or environment variables. Add new records after review.
"""
from dataclasses import dataclass

DOC = "Design/PracticeDevelopment/"
REV = DOC + "Immersive/"
UNITY = "New Unity Project/Assets/"
A = UNITY + "Practice/"
S = "scripts/"
Y = A + "Scripts/"
P = "Practice/"
R = P + "Resources/"
LOG = DOC + "DEVELOPMENT_LOG.md"
REGISTER = DOC + "Room-asset-register.md"
VENUES = REV + "Places/ArtSources.md"
CC0 = "https://creativecommons.org/publicdomain/zero/1.0/"
OFLLINK = "https://openfontlicense.org/ofl-faq/"
PIN = "d50d12f162efc7bde4ce60f64b03949c56c9f317"
PRACTICE = "PULSE practice project with OpenAI Codex assistance"
OPEN = "Public grant on identified inputs only. Retain source notice and verify permissions for the exact submission."
TEAM = "Record contributors, AI use and original decisions. Confirm rights and eligibility before reuse."
OWNER = "Identify creators, verify upstream components and obtain required written permission."
PROJECT = "Project work. No public licence or separate permission established here."


@dataclass(frozen=True)
class Source:
    id: str
    creator: str
    original_source: str
    licence_record: str
    publisher_terms: str
    modification: str
    use: str
    further_review: str
    evidence: str
    inputs: str = ""


sources: dict[str, Source] = {}
files: dict[str, tuple[str, str]] = {}


def source(*args):
    item = Source(*args)
    if item.id in sources:
        raise ValueError("Duplicate source ID")
    sources[item.id] = item


def project(code, origin, evidence, modification, use, inputs="", review=TEAM):
    source(code, PRACTICE, origin, PROJECT, "", modification, use, review, evidence, inputs)


def link(base, code, names, supplied=""):
    for name in names:
        path = "Assets/" + (base.rstrip("/") + "/" if base else "") + name
        if path in files:
            raise ValueError("Duplicate asset approval")
        files[path] = (code, supplied)


def group(base, code, names, suffix):
    link(base, code, [x + suffix for x in names.split("|")])


# Earlier free assets. The publisher's bundled notice applies to the named input.
# Its scope does not extend to the assembled room, the project or a competition entry.
INT = P + "Art/Interiors/"
FIELD = P + "Art/Field/"
ALP = P + "Art/Alpine/"
for key, kit, revision, folder, licence_file, meshes, change, use in (
    ("furniture", "furniture-kit", "2.0", INT+"Furniture", "License.txt",
     "bench benchCushion chairModernCushion chairRounded kitchenCabinet kitchenCabinetDrawer "
     "kitchenCoffeeMachine kitchenFridge kitchenSink lampSquareCeiling plantSmall1 pottedPlant stoolBar table tableRound",
     "Centered pivots, remapped UVs, walnut and green palette.", "Original café and dining furniture. Some retained as fallback."),
    ("food", "food-kit", "2.0", INT+"Food", "License.txt",
     "apple bowl glass loaf-baguette muffin mug plate-rectangle plate salad sandwich shaker-salt",
     "Centered pivots. Original UVs and palette. Selected decoration heights adjusted on scene copies.",
     "Meals, dishes, café service and dining errands."),
    ("vehicles", "car-kit", "3.1", FIELD+"car-kit", "License.txt", "box cone delivery van",
     "Consolidated meshes and shared palette.", "Freight vehicles, traffic cones, cartons and errands."),
    ("industrial", "city-kit-industrial", "2.0", FIELD+"city-kit-industrial", "License.txt",
     "building-c building-f building-p chimney-medium detail-tank shipping-container-a water-tower",
     "Consolidated meshes and shared palette.", "Inherited freight-yard scenery including fallback structures."),
    ("forest", "nature-kit", "2.1", ALP.rstrip("/"), "Kenney Nature Kit License.txt", "SnowlineForest",
     "Three pines and one rock resized, recolored and grouped. Fitted snow caps.",
     "Inherited alpine forest fallback, separate from the newer venue mesh."),
):
    notice = UNITY + folder + "/" + licence_file
    source(key, "Kenney", "https://kenney.nl/assets/" + kit,
           "CC0 1.0 on " + kit + " " + revision + " per included publisher notice", CC0,
           change, use, OPEN, notice)
    link(folder, key, [name+".obj" for name in meshes.split()])
    if key != "forest":
        link(folder, key, ["Palette.png"])

PH = "https://polyhaven.com/license"
PH_MODELS = {
    "drill_press_01": "Viktor",
    "bench_vice_01": "Antanas Kep (model and textures), Yann Kervran (rig)",
    "metal_tool_chest": "John Hutcheson (model and textures), Yann Kervran (rig)",
    "adjustable_wrench": "Mateusz Sadek",
    "metal_stool_02": "Ulan Cabanilla",
}
PH_FLOORS = {
    "asphalt_04": "Sergej Majboroda (photography), Jenelle van Heerden (processing)",
    "concrete_floor_02": "Rob Tuytel",
}
for slug, maker in {**PH_MODELS, **PH_FLOORS}.items():
    model = slug in PH_MODELS
    source(slug, maker + " via Poly Haven", "https://polyhaven.com/a/" + slug, "CC0 1.0 on downloadable asset", PH,
           "Static pose, reduced mesh, softened 512-pixel albedo." if model else "Downsampled, contrast adjusted.",
           "Workshop prop and finish." if model else "Road and workshop floor finishes.",
           OPEN + " Website stills are separate.", A + "Art/Field/Credits.txt")
    link(FIELD, slug, [slug+".obj", slug+"-albedo.jpg"] if model else [slug+".jpg"])

# Project-made materials may use third-party textures. Their material files retain a
# separate source ID. The generator resolves the actual texture GUIDs from staged YAML.
project("interior-finish", A+"Editor/InteriorArt.cs", A+"Art/Interiors/Sources.txt",
        "Shared materials, glazing, wood, stone, paints and palette assignments.", "Interior finishes.")
group(INT+"Materials", "interior-finish",
      "Brick enamel|Brushed pewter|Canteen blue|Daylight pane|Food palette|Furniture palette|Honey ash|Juniper green|"
      "Moss tile|Oat plaster|Pale limestone|Warm black|Warm sand floor|Warm slate floor", ".mat")
project("field-finish", A+"Editor/FieldArt.cs", A+"Art/Field/Credits.txt",
        "Paint, metal, floor, palette and albedo assignments.", "Freight and workshop finishes.")
group(FIELD+"Materials", "field-finish",
      "Blue-black enamel|Clerestory daylight|Dusty verge|Galvanized steel|Industrial wall plinth|Milled asphalt|"
      "Oiled beech|Red oxide enamel|River teal|Rolling door panels|Roof deck|Rubber graphite|Service apron|Signal ochre|"
      "Warm white enamel|Worn shop concrete|car-kit palette|city-kit-industrial palette", ".mat")
link(FIELD+"Materials", "field-finish", [slug+" coat.mat" for slug in PH_MODELS])
project("refuge", A+"Art/Alpine/Source~/build_shelter.py", A+"Art/Alpine/Credits.txt",
        "Built refuge, furniture, palette, terrain, skyline and snow particle artwork.", "Older shelter and weather.")
link(ALP, "refuge", ["NorthRidgeRefuge.obj","RefugePalette.mat","RefugePalette.png","SawtoothRidges.obj",
                     "SnowGrain.png","Spindrift.mat","TrailClearing.obj"])

# Letters embedded in print sheets are distinct from bundled font binaries.
for key, folder, maker in (
    ("fraunces","fraunces","Fraunces Project Authors. Undercase Type, Phaedra Charles and Flavia Zimbardi"),
    ("dm","dmsans","DM Sans Project Authors. Colophon Foundry"),
    ("barlow","barlowcondensed","Barlow Project Authors. Jeremy Tribby"),
):
    source(key, maker, "https://github.com/google/fonts/tree/"+PIN+"/ofl/"+folder,
           "SIL Open Font License 1.1", "https://raw.githubusercontent.com/google/fonts/"+PIN+"/ofl/"+folder+"/OFL.txt",
           "Rasterized or outlined fixed lettering. Font files stay outside Unity.", "Venue graphics and type.",
           "Retain source and licence link. Recheck if distributing a font file.", S+"Places/printwork.py")
source("din", "H. Berthold AG per face metadata. Linotype Library GmbH copyright notice",
       "DIN Alternate Bold.ttf", "Local proprietary font. Graphics-use terms need verification.",
       "https://www.apple.com/legal/sla/", "Rasterized dial, units, scale and register lettering.",
       "RidgeInstruments Print.png, material and instrument display.",
       "Check applicable font and OS terms, or rebuild the lettering with an approved OFL face.",
       S+"RoomCheck/Trail/instrument.py")
source("legacy-font", "Unity supplied runtime font", "LegacyRuntime.ttf",
       "Built-in resource. Verify applicable Unity terms.", "https://unity.com/legal/terms-of-service/software",
       "Referenced through Unity’s built-in font API.", "Existing world labels and panels.",
       "Review engine and font notices in the intended build.", Y+"Interface/PulseSurface.cs")
source("hand-type", PRACTICE, S+"InstrumentArt/printwork.py", PROJECT, "",
       "Custom stroke alphabet and field symbols.", "Equipment print and labels.", TEAM, REV+"FieldKit/Review.md")

# Supplied early characters and related adaptations. Keep source spellings, including .blend1.
CHAR = P+"Characters"
for key, original, names in (
    ("boy", "Boy_Model_Real.blend1", ["Boy.obj","Boy.prefab","PracticeBoy.fbx"]),
    ("girl", "Girl_Model_Real.blend", ["Girl.obj","Girl.prefab","PracticeGirl.fbx"]),
    ("man", "Man_Model_Real.blend", ["Man.obj","Man.prefab","DiningMan.fbx","PracticeWorkshopMan.fbx","WorkshopMan.obj"]),
    ("woman", "Women_Model_Real.blend", ["Woman.obj","Woman.prefab","PracticeWoman.fbx"]),
    ("rook", "Man_Model_2_Bot.blend", ["Rook.obj","Rook.prefab"]),
):
    source("original-"+key, "Supplied Blender design. Individual author unconfirmed.", original,
           "Private handoff. No separate public licence or consent letter established.", "",
           "Removed studio objects and converted meshes. Human rig, motion and case adaptations where applicable.",
           "Heart-badge instructor." if key=="rook" else "Earlier character, motion reference and fallback.",
           OWNER, LOG)
    link(CHAR, "original-"+key, names, original)
project("palette", A+"Characters/CharacterPalette.png", LOG,
        "Prepared shared swatches and alternate shirt colors.", "Original cast and instructor palette.",
        "original-boy original-girl original-man original-woman original-rook", OWNER)
link(CHAR, "palette", ["Cast colours.mat","CharacterPalette.png"]+
     ["Shirt"+tone+ext for tone in ("Indigo","Ochre","Plum","Sage") for ext in (".mat",".png")])
project("motion", A+"Characters/PracticeWoman.fbx", REV+"Cast/README.md",
        "Legacy practice rigs and movements retargeted to later characters.", "Motion sources and controller reference.",
        "original-boy original-girl original-man original-woman", OWNER)
project("variants", A+"Resources/CastPresentation/ManTrailHand.fbx", REGISTER,
        "Cold hand and protected forearm visual variants.", "Older injury presentation.",
        "original-man original-woman", OWNER)
link(R+"CastPresentation", "variants", ["ManTrailHand.fbx","WomanWorkshopInjury.fbx"])
project("rook-portrait", "Man_Model_2_Bot.blend", LOG,
        "Rendered still and inherited animation sheet. Exact animation sheet tool unconfirmed.",
        "ROOK instruction card and fallback.", "original-rook", OWNER)
link(R, "rook-portrait", ["RookInstructor.png","RookAnimation.png"], "Man_Model_2_Bot.blend")
project("rook-rig", S+"RookMotion/build.py", REV+"RookMotion/README.md",
        "Bound 66 OBJ islands to 14 joints, added eye shapes and ceramic shading.",
        "Animated instructor.", "original-rook palette", OWNER)
link(R+"RookMotion", "rook-rig", ["RookCeramic.shader","RookRig.fbx"], "Man_Model_2_Bot.blend")

# Pack-wide attribution is documented. The individual masters are private and not read by this tool.
CAST = "Amara Ava Daniel Ethan Evelyn Isla Lucas Marcus Maya Noah Olivia Sofia".split()
source("mh", "MakeHuman Community, Data Collection AB, Joel Palmius and Jonas Hauquier per supplied credits",
       "https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html",
       "Core assets and identified system pack entries recorded as CC0. MPFB code has separate terms.",
       "https://static.makehumancommunity.org/about/license.html",
       "Base shapes, UVs, hair, skin, eyes, teeth and clothing per handoff.",
       "MakeHuman and MPFB2 inputs to the twelve supplied masters.",
       "Check each used item and any additional assets against the supplied credits.", REV+"Cast/README.md")
source("resting", "Resting Cast supplier. Individual character authors unconfirmed.", "Resting_Cast_12.zip, revision 2",
       "Supplied credits identify CC0 inputs. No blanket clearance for completed characters or adaptations.", "",
       "AI-assisted mesh reduction, rigging, hair, garment weights, treatment masks, atlases and expressions.",
       "Twelve characters including the resting infant.", OWNER, REV+"Cast/README.md", "mh")
project("wardrobe", S+"CastPipeline/wardrobe.py", REV+"Cast/Wardrobe.md",
        "Added measured garment geometry, surface data and compatible joint weights for eleven characters.",
        "Workwear, visitor and winter layers.", "resting", OWNER)
for name in CAST:
    link(R+"PulseCast", "resting", [name+".fbx",name+"_Atlas.png"], name+".blend")
    if name!="Isla":
        link(R+"PulseWardrobe","wardrobe",[name+"_Gear.fbx"],name+".blend")
link(R+"PulseWardrobe","wardrobe",["Gear_Atlas.png"])
project("cast-shader",A+"Resources/PulseCastSurface.shader",REV+"Cast/README.md",
        "Project shader for the local texture and rig pipeline.", "Character surfaces.")
link(R, "cast-shader", ["PulseCastSurface.shader"])

# Earlier scene and panel sources, retained originals and preview media.
project("lobby", UNITY+"Editor/First180LobbyGenerator.cs", LOG,
        "Gallery architecture, sculpture, finishes, original lighting and lobby preview.",
        "Preserved gallery and older preview image.", "legacy-font")
link("", "lobby", ["Preview/FIRST180_Lobby_Preview.png", "Scenes/FIRST180_Lobby.unity"])
group("Materials/FIRST180","lobby",
      "Amber Foliage|Architectural White|Brushed Metal|Ceiling Diffuser|Ceiling Walnut|Display Glass|Display Panel|"
      "Floor Black|Floor Charcoal|Gallery Ceramic|Gallery Flooring|Lobby Cyan|Scenario 01|Scenario 02|Scenario 03|"
      "Scenario 04|Scenario 05|Sculpture Orange|Soft White|Tree Trunk|Warm Concrete", ".mat")
ROOMS = ("Cafe_Anaphylaxis","Dining_ObstructedAirways","Road_Hemorrhaging","Workshop_LostLimb","Trail_Frostbite")
project("scenes",A+"Editor/PracticeBuilder.cs",LOG,
        "Assembled five settings, physical interfaces, treatments and configuration. Later changes are layered at runtime.",
        "TrainingHub and practice scenes. Serialized asset references listed separately.", "legacy-font")
link(P+"Scenes","scenes",[x+".unity" for x in (*ROOMS,"TrainingHub")])
link(P+"Configs","scenes",[x+".asset" for x in ROOMS])
project("xr",A+"Editor/PulsePlatformXR.cs",REV+"Platform/Quest-and-desktop.md",
        "Project-specific loader and device configuration.", "OpenXR and runtime settings.")
link(P+"Configs","xr",["XRSettings.asset"])
link("XR","xr",["Loaders/OpenXRLoader.asset","Settings/OpenXR Editor Settings.asset","Settings/OpenXR Package Settings.asset"])
project("shared", A+"Editor/PracticeEnvironmentArt.cs", LOG,
        "Unity materials, response surfaces and world lettering shader.", "Shared scene and equipment finishes.", "legacy-font")
group(P+"Materials","shared","Blue glazing|Brushed steel|Clinical teal|Graphite|Mannequin skin|Oak|Safety amber|Snow|Symptom marker|Warm ceramic",".mat")
link(P+"Art/Shared","shared",["Brushed rails.mat","Caster rubber.mat","Deep enamel.mat",
                             "Linen enamel.mat","World type.mat","WorldLettering.shader"])
TOOLS = "backblows call epinephrine loosen monitor preserve pressure protect rub safety shelter thrusts tourniquet water".split()
project("earlier-equipment",A+"Editor/ResponseToolArt.cs",LOG,
        "Custom shapes and swatches for shared training equipment.", "Fourteen original tool assets and materials.")
link(P+"Art/Shared/Equipment","earlier-equipment",[x+".asset" for x in TOOLS]+
     [x+".mat" for x in "Amber Blue Graphite Linen Mint Rust Steel Teal".split()])
project("mark",A+"Resources/PulseWordmark.png",LOG,
        "Geometric letters and ECG trace with baked glow.", "Wordmark and sign materials.")
link(R,"mark",["PulseWordmark.png","PracticeGalleryLettering.mat","PulseSign.mat"])
project("interface",Y+"Interface/PulseSurface.cs",REV+"DesignDecisions.md",
        "Project shaders for panels and communication.", "World-space interface graphics.", "legacy-font")
link(R,"interface",["CommunicationSurface.shader","PracticePanelSurface.shader"])
project("errands",Y+"RoutineProps.cs",REGISTER,"Configured existing meshes, color material and pose data.",
        "Activity props and source references.", "vehicles food adjustable_wrench")
link(R,"errands",["RoutineProps.asset"])
project("room-photos",A+"Editor/LobbyWindowPhotos.cs",LOG,
        "Rendered earlier room views for gallery windows.", "Previous stills and materials retained as fallback.",
        "scenes", "Check each visible item against the historical room register. Track old captures even if inactive.")
link(R+"LocationViews","room-photos",[x+y for x in ROOMS for y in ("-photo.jpg",".mat")])

# New project artwork. Dependencies identify the inputs that informed the collection,
# not a claim that every referenced source is visibly present in every individual file.
project("places",S+"Places/build.py",VENUES,
        "Modeled furnishings, structure and scenery. Baked daylight, procedural grain, illustrated signs and shaders.",
        "Switchback, Relay Hall, Parcel Exchange, Fabrication and North Ridge.", "fraunces dm barlow")
VENUE_NAMES = ("Switchback","RelayHall","ParcelExchange","Fabrication","NorthRidge")
link(R+"Places","places",[x+y for x in VENUE_NAMES for y in (".fbx"," Bounce.png"," Finish.mat"," Print.png")]+
     ["Surface Grain.png","VenueGlass.shader","VenueSurface.shader","Window Glass.mat"])
for code, root, script, doc, names, change, use, parents in (
    ("gallery","GalleryArt","GalleryArt/build_gallery.py","GalleryArt/README.md",
     "Gallery Bounce.png|Gallery Finish.mat|Gallery Print.png|Gallery.fbx",
     "Built tactile gallery, planted ring, portals, signage, lighting and prints.", "Optional gallery finish.", "mark fraunces dm barlow"),
    ("stations","ExhibitArt","ExhibitArt/build_exhibits.py","ExhibitArt/README.md",
     "EquipmentCounter.fbx|Exhibit Bounce.png|Exhibit Finish.mat|Exhibit Print.png|ProgressConsole.fbx",
     "Custom joinery, instrument openings and baked lighting.", "Lobby equipment and progress stations.", "dm"),
    ("review","ReviewStudio","ReviewStudio/build_studio.py","ReviewStudio/README.md",
     "ReviewAlcove Bounce.png|ReviewAlcove Finish.mat|ReviewAlcove Print.png|ReviewAlcove.fbx|ReviewDisplay.fbx",
     "Built a courtyard review nook, display housing, printed art and sampled lighting.", "Debrief setting.", "dm fraunces"),
    ("directions","Wayfinding","Wayfinding/build_wayfinding.py","Wayfinding/README.md",
     "Wayfinding Finish.mat|Wayfinding Print.png|Wayfinding.fbx",
     "Built two-sided signage, destination graphics, trim and ledge treatments.", "Return and equipment landmarks.", "fraunces dm barlow"),
    ("hands","ResponderHands","HandArt/ResponderHands.blend","Hands/README.md",
     "Left.fbx|Right.fbx|ResponderGlove.mat|GloveWeave.png",
     "Modeled and deformed hands, glove weave and material.", "Player hand visuals.", ""),
    ("personal","PersonalKit","PersonalKit/build_kit.py","PersonalKit/README.md",
     "Pouch.fbx|Wrist.fbx", "Modeled belt and wrist accessories.", "Personal equipment.", "kit"),
    ("stand","FieldStand","FieldStand/stand.py","FieldStand/README.md",
     "Stand.fbx", "Built support geometry measured against project equipment.", "Field equipment support.", "kit"),
    ("recovery","FieldCareArt","FieldCareArt/build_care.py","FieldCareArt/README.md",
     "Recovery.fbx", "Articulated insulated case with covered interior.", "Workshop recovery prop.", "kit"),
    ("lessons","RookLessons","RookLessons/make_lessons.py","RookLessons/README.md",
     "Gestures.png", "Staged Blender demonstrations using the supplied rigs, wardrobe and project equipment.",
     "Training illustration atlas.", "resting wardrobe motion hands kit recovery winter-care"),
):
    project(code, S+script, REV+doc, change, use, parents)
    link(R+root,code,names.split("|"))
project("kit",S+"InstrumentArt/FieldKit.blend",REV+"FieldKit/Review.md",
        "Custom equipment meshes, printed treatment labels, shader and texture atlas.",
        "Cart, phone, case, treatment items and fitted variants.", "hand-type")
link(R+"FieldKit","kit",[x+".fbx" for x in TOOLS+["kit","pressure_applied","tourniquet_applied"]]+
     ["EquipmentPrint.shader","FieldPrint.png","FieldSurface.mat"])
project("winter-care",S+"FieldCareArt/build_care.py",REV+"FieldCareArt/README.md",
        "Fitted project fabrics and bind joints to each adult. Body used for fit.",
        "Seven character-specific cold care sets.", "wardrobe")
for name in ("Amara","Daniel","Ethan","Evelyn","Marcus","Olivia","Sofia"):
    link(R+"FieldCareArt","winter-care",["Trail_"+name+".fbx"],name+".blend")

for code, root, script, doc, names, use, parents in (
    ("cafe-service","Cafe/Resources","Cafe/author.py","Cafe/Checkpoint.md","SwitchbackService.fbx",
     "Café service.", "places"),
    ("lunch-service","Dining/Resources","Dining/service_art.py","Dining/Checkpoint.md","RelayLunchService.fbx",
     "Dining service.", "places"),
    ("dispatch","Parcel/Resources/ParcelDispatch","Parcel/rack.py","Parcel/Checkpoint.md","RiversideFile.fbx",
     "Dispatch documents and rack.", "places"),
    ("bench","Workshop/Resources/PulseWorkshop","Workshop/hardware.py","Workshop/README.md",
     "WorkshopFinish.mat|WorkshopHardware.fbx", "Workshop inspection hardware.", "places"),
    ("gauge","Trail/Resources/NorthRidge","Trail/instrument.py","Trail/Handoff.md",
     "RidgeInstruments Finish.mat|RidgeInstruments Print.png|RidgeInstruments.fbx", "Trail instrument, wind dial and route graphic.", "din"),
):
    project(code, S+"RoomCheck/"+script, REV+"Rooms/"+doc,
            "Authored new activity geometry aligned to the measured scene and its existing surfaces.", use, parents)
    link(P+"Scenarios/"+root,code,names.split("|"))

for key, location, parents in (
    ("cafe-window","Switchback","food"),
    ("lunch-window","RelayHall","food"),
    ("dispatch-window","ParcelExchange","vehicles"),
    ("bench-window","Fabrication","bench "+" ".join(PH_MODELS)),
    ("trail-window","NorthRidge",""),
):
    project(key,S+"WindowArt/frames.py",REV+"WindowArt/README.md",
            "Rendered two layers of existing settings with posed characters. Reused materials and routine fixtures.",
            location+" portal during ordinary activity.", ("places wardrobe motion "+parents).strip(),
            "Review all upstream cast, typography and prop credits before using the stills.")
    link(R+"WindowArt",key,[location+x for x in (" Room.png"," Detail.png",".mat")])
project("portal-shader",A+"Resources/WindowArt/VenueWindow.shader",REV+"WindowArt/README.md",
        "Depth-layer rendering using project image pairs.", "Gallery entrances.")
link(R+"WindowArt","portal-shader",["VenueWindow.shader"])

# Only explicitly reviewed audio is listed by name. Unknown voice clips never enter the paths table.
source("ambience","PULSE practice project, individual creator unconfirmed",
       "Cafe.wav, Commons.wav, Road.wav and Workshop.wav",PROJECT,"",
       "Four synthesized loops per project log. Exact production sessions need verification.",
       "Café, dining, road and workshop ambience.", "Preserve production records and verify the author and acquisition terms.",LOG)
link(R+"LocationSound","ambience",[name+".wav" for name in ("Cafe","Commons","Road","Workshop")])
source("voice-hold","Unknown", "Tracked legacy voice group, filenames withheld",
       "Provider, permissions, terms and purchase history unresolved.", "",
       "Retained outside Assets with original metadata. No audio analyzed.", "Archived narration, excluded from the player.",
       "Do not treat as cleared. Keep outside the project pending a documented decision.", DOC+"Legacy/README.md")
project("foley",Y+"PracticeAudio.cs",REGISTER,
        "Existing procedural sound generation in code.", "Physiological cues, interactions and incident effects.")
project("speech-input","tools/PulseSpeech/PulseSpeech.m",REV+"Speech/Validation.md",
        "Built local command bridge. Platform APIs and development signing need separate review.",
        "macOS plug-in and Android permission configuration. No recorded voices supplied by these files.")
link("Plugins/PulseSpeech","speech-input",["macOS/libPulseSpeech.dylib",
     "PulsePermissions.androidlib/build.gradle","PulsePermissions.androidlib/src/main/AndroidManifest.xml"])
