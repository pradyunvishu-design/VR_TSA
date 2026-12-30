"""Version-specific notes on editor packages, assembly inputs and art tools."""
import json
import re

from catalog import REV, S

EDITOR = "6000.5.10f1"
MANIFEST = "New Unity Project/Packages/manifest.json"
LOCK = "New Unity Project/Packages/packages-lock.json"
VERSION = "New Unity Project/ProjectSettings/ProjectVersion.txt"
ENGINE_TERMS = "https://unity.com/legal/terms-of-service/software"
COMPANION = "https://unity.com/legal/licenses/unity-companion-license"
DISTRIBUTION = "https://unity.com/legal/licenses/unity-package-distribution-license"
REGISTRY = "https://packages.unity.com"

# SHA-256 values of exact publisher notice files read during the review. Never
# assume a new release retains these terms, export binaries or inspect user caches.
NOTICES = {
    "com.unity.inputsystem": ("1.20.0", "registry", "Unity Companion License", COMPANION,
        "419718e59cd6c1f9c3ed80bd004394504bed368c23ad8665cce1792a33c8a02c", "", ""),
    "com.unity.ugui": ("2.5.0", "builtin", "Unity Companion License", COMPANION,
        "a8e0cae87b2edb8c205ae6c308f20b89a09f32d62bd4a3ff0343bb4724a4201e", "", ""),
    "com.unity.multiplayer.center": ("1.0.1", "builtin", "Unity Package Distribution License", DISTRIBUTION,
        "e6522fc3e87017b4950060c58fac8478ecc96ba84ce48f4678b73dc1289d6c03",
        "Included notice states no third-party software.",
        "85105d078ca8cdcd75fbb5e7ddb75d5b569f0e20270d3b9f387f37c30130b720"),
    "com.unity.xr.core-utils": ("2.6.0", "registry", "Unity Companion License", COMPANION,
        "729d2121f79da7d543602c8dbafe84779dcfdaa203156f3dac9bd0605c973818", "", ""),
    "com.unity.xr.legacyinputhelpers": ("3.0.1", "registry", "Unity Companion License", COMPANION,
        "790db82033a60329a48311690da2335bce736add45f66666652d8153d43efb81",
        "Google arm-model sources under Apache 2.0. Preserve applicable notices.",
        "f21b4d545deb1225278bba935e7d9ee07cee5dcb447d3287ea0bd9c21b215e95"),
    "com.unity.xr.management": ("4.5.3", "registry", "Unity Companion License", COMPANION,
        "7a6f61c0a6481885ab097422dae29b53feabd8b490ece147c7b0620cb7943a04", "", ""),
    "com.unity.xr.openxr": ("1.16.1", "registry",
        "Unity Companion License on source code. Unity Package Distribution License otherwise.",
        COMPANION+" | "+DISTRIBUTION,
        "579ae5e666c4d955c1a0f6904d2fe9319d2bd94d38120fd1a50feb78ce87ce0f",
        "Khronos OpenXR-SDK-Source under Apache 2.0. Oculus OpenXR Mobile SDK under Oculus SDK License Agreement.",
        "9eb9e8d5c757ce3e6c4748090444ea9854f6b9419727f559939fda2d4023da6b"),
}
MODULES = set(("accessibility adaptiveperformance ai androidjni animation assetbundle audio cloth director "
               "hierarchycore imageconversion imgui jsonserialize particlesystem physics physics2d "
               "physicscore2d screencapture subsystems terrain terrainphysics tilemap ui uielements umbra "
               "unityanalytics unitywebrequest unitywebrequestassetbundle unitywebrequestaudio "
               "unitywebrequesttexture unitywebrequestwww vectorgraphics vehicles video wind xr").split())
ALLOWED = set(NOTICES) | {"com.unity.modules."+module for module in MODULES} | {"com.unity.pipeline"}
FIELDS = ("package", "requested", "locked", "depth", "locked_source", "origin", "status",
          "licence_record", "terms", "licence_sha256", "additional_notice", "notice_sha256")


def packages(inputs):
    """Read only expected identifiers and plain versions. Never echo unknown values."""
    requested = json.loads(inputs[MANIFEST])["dependencies"]
    locked = json.loads(inputs[LOCK])["dependencies"]
    if not isinstance(requested,dict) or not isinstance(locked,dict) or not requested or not locked:
        raise ValueError("Missing package records")
    if (set(requested) | set(locked)) - ALLOWED:
        raise ValueError("New package IDs require review")
    for key in sorted(set(requested)|set(locked)):
        want = requested.get(key,"")
        desc = locked.get(key,{})
        version = desc.get("version","")
        for v in (want,version):
            if v and not re.fullmatch(r"[0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4}(?:-(?:exp|pre|preview|rc)\.\d{1,4})?",v):
                raise ValueError("Only explicit numeric Unity versions can be listed")
        depth = desc.get("depth","")
        kind = desc.get("source","")
        if key in locked and (kind not in {"builtin","registry"} or not isinstance(depth,int) or not version):
            raise ValueError("Review nonstandard lock source")
        if "url" in desc and desc["url"] != REGISTRY:
            raise ValueError("Custom package source withheld")
        if kind=="registry" and desc.get("url")!=REGISTRY:
            raise ValueError("Unexpected registry")
        origin = (REGISTRY+"/"+key if kind=="registry" else
                  "Unity Editor built-in package" if kind=="builtin" else "No lock source")
        state = ("manifest only" if not version else "request differs from lock" if want and want!=version
                 else "direct" if want else "transitive" if depth else "lock only")
        evidence = NOTICES.get(key)
        if evidence and evidence[:2]==(version,kind):
            terms = evidence[2:]
        elif key.startswith("com.unity.modules.") and (version,kind)==("1.0.0","builtin"):
            terms = ("Built-in module. Review matching Unity Editor terms and notices.",ENGINE_TERMS,"","","")
        else:
            state += " / verify terms"
            terms = ("Terms unverified for this record.","","","","")
        yield dict(zip(FIELDS,(key,want,version,depth,kind,origin,state,*terms),strict=True))


# Development tools are separate from included assets. These are versioned review
# observations, not a live machine fingerprint or an installation claim.
TOOLS = (
    ("Unity Editor",EDITOR,"Unity Technologies","Project target. Match ProjectVersion.txt.",
     "Unity Editor Software Terms and installed notices.",ENGINE_TERMS,VERSION),
    ("Unity .NET SDK and Roslyn","net8.0 test target","Microsoft and Unity","Offline C# checks only.",
     "Review SDK distribution notices.","https://github.com/dotnet/sdk",S+"PracticeQA/compile.py"),
    ("Blender Python module","5.3.1","Blender project","Model generation, FBX reimports and offline renders.",
     "GPL-3.0 per bpy package.","https://pypi.org/project/bpy/5.3.1/",S+"CastPipeline/requirements.txt"),
    ("Python","3.13 art pipeline","Python Software Foundation","Authoring and QA.",
     "PSF License Version 2 with additional notices.","https://docs.python.org/3.13/license.html",REV+"WindowArt/README.md"),
    ("NumPy","2.6.0","NumPy contributors","Offline geometry and textures.",
     "Package metadata includes BSD-3-Clause, 0BSD, MIT and CC0-1.0.","https://pypi.org/project/numpy/2.6.0/",S+"CastPipeline/requirements.txt"),
    ("SciPy","1.18.1","SciPy developers","Geometry, fitting and offline checks.",
     "BSD software with additional component notices.","https://pypi.org/project/scipy/1.18.1/",S+"CastPipeline/requirements.txt"),
    ("Pillow","13.0.0","Pillow contributors","Rasterized artwork and review sheets.",
     "MIT-CMU per package metadata.","https://pypi.org/project/pillow/13.0.0/",S+"CastPipeline/requirements.txt"),
    ("PyYAML","6.0.5 review environment","PyYAML contributors","Offline serialized layout checks.",
     "MIT per package metadata.","https://pyyaml.org/wiki/PyYAML",S+"VenueReview/layout.py"),
    ("Embreex","4.4.0.post1 review environment","Embreex contributors","Offline ray tests.",
     "Review wrapper and bundled Embree notices.","https://pypi.org/project/embreex/",REV+"VenueReview/README.md"),
    ("ispc-texcomp","1.0.1","Rudolf Kolbe and Intel","Offline texture validation.",
     "MIT per tool record.","https://pypi.org/project/ispc-texcomp/1.0.1/",REV+"Places/RenderBudget.md"),
    ("texture2ddecoder","1.0.6","Rudolf Kolbe and decoder contributors","Offline texture validation.",
     "MIT for relevant routines per tool record.","https://pypi.org/project/texture2ddecoder/1.0.6/",REV+"Places/RenderBudget.md"),
    ("astc-encoder-py","0.1.12","Rudolf Kolbe and Arm","Offline texture validation.",
     "MIT wrapper and Apache 2.0 encoder per tool record.","https://pypi.org/project/astc-encoder-py/0.1.12/",REV+"Places/RenderBudget.md"),
    ("FFmpeg","Edition unrecorded","FFmpeg contributors","Offline pose plates.",
     "Licence varies by build. Check installed options.","https://ffmpeg.org/legal.html",REV+"RookMotion/README.md"),
    ("Local Arial and Helvetica","Editions unconfirmed","System fonts, foundry credits require review","Reference sheets and QA only.",
     "Check local font terms before sharing outputs.","https://www.apple.com/legal/sla/",REV+"RookMotion/README.md"),
    ("MPFB2","Supplied archive reference","MakeHuman Community","Upstream cast authoring tool named in supplied credits.",
     "GPL code, separate from asset grants.","https://github.com/makehumancommunity/mpfb2",REV+"Cast/README.md"),
    ("Platform speech APIs","OS and SDK versions to verify","Apple, Microsoft and Android platform providers",
     "Optional device-local command input and native plug-in build. Device availability untested.",
     "Check current platform API terms, permissions and signing.","https://developer.apple.com/documentation/speech",REV+"Speech/Validation.md"),
    ("OpenAI Codex","Session version unrecorded","OpenAI","AI-assisted planning, coding, artwork, testing and documentation.",
     "Disclose actual contributions and review applicable service terms.","https://openai.com/codex/",REV+"EventReview.md"),
    ("Git","Version unrecorded","Git contributors","Source control and index review.",
     "Review licence if redistributing the tool.","https://git-scm.com/",S+"PracticeQA/README.md"),
)
TOOL_FIELDS = ("tool", "version_record", "provider", "use", "terms_review", "publisher", "local_record")
