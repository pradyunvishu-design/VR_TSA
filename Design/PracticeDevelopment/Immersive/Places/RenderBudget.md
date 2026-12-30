# PULSE practice · Venue rendering budget

**Expected saving on supported GPUs is 16 MiB for the daylight texture in one room and 20 MiB for the gallery with both exhibits.** The source PNGs, artwork resolution, text sheets, contact shadows, surface grain, normals, scene geometry, colliders and live interactions stay in place. The changes affect the seven daylight import profiles, their authoring defaults and two surface shaders.

## Texture cost

The six 2048² atlases and the shared 1024² exhibit atlas formerly used uncompressed RGB. Unity expands RGB24 to 32 bits per texel on the GPU. The new profiles select BC7 for Standalone and ASTC 4×4 for Android. Both use 16 bytes per 4×4 block and keep the original UVs, mip chains and trilinear sampling. All other platform profiles retain their prior settings. Format IDs 25 and 48 were checked against the installed Unity 6000.5.10f1 managed editor metadata. The [Unity 6.5 GPU texture reference](https://docs.unity.com/en-us/engine/6000.5/manual/materials-and-shaders/textures/textures-getting-started/texture-compression-formats/texture-formats-reference) gives the platform and storage details.

| Daylight texture payload with mipmaps | Previous GPU | New GPU | Saving |
|---|---:|---:|---:|
| One room | 21.33 MiB | 5.33 MiB | 16 MiB |
| Gallery plus two exhibits | 26.67 MiB | 6.67 MiB | 20 MiB |
| All seven atlas files combined | 133.33 MiB | 33.33 MiB | 100 MiB |

The last row adds every atlas even though play normally loads one area at a time. Before player packaging, the corresponding raw mip data is about 100 MiB at RGB24 and 33.33 MiB in the new block formats. Actual player download size, resident set and frame time require measurements on a build.

Windows GPUs supporting DirectX 11 class features, including integrated GPUs of that class, and native macOS Metal builds are the intended BC7 targets. ASTC should be checked on the selected Android headset. Unity documents the exceptions for older PCs, macOS OpenGL and older Android devices in its [platform guidance](https://docs.unity.com/en-us/engine/6000.5/manual/materials-and-shaders/textures/textures-getting-started/texture-compression-formats/texture-choose-format-by-platform) and [format table](https://docs.unity.com/en-us/engine/6000.5/manual/materials-and-shaders/textures/textures-getting-started/texture-compression-formats/texture-formats-reference). Unsupported devices can expand the texture to RGBA32 while retaining a compressed copy, which may use more memory than the previous profile. See [Unity’s fallback behavior](https://docs.unity.com/en-us/engine/6000.5/manual/materials-and-shaders/textures/textures-getting-started/texture-compression-formats/fundamentals). For a known unsupported build, clear the affected platform override to use the uncompressed default. WebGL has no new override.

## Renderers and visibility

The [budget probe](../../../../scripts/Places/check_render_cost.py) reopened the eight shipped FBXs in Blender, checked their material and import assumptions and sampled 65 existing authoring cameras. It tested bounds against camera frusta at the initial pose. Values below cover only the new art except the lighting column, which counts active lights in the original serialized scene hierarchy. The art adds **zero** realtime lights or shadow caster passes.

| Area | Opaque + glass | FBX triangles | Candidate draws, min / median / max | Scene lights / shadowed |
|---|---:|---:|---:|---:|
| Gallery and both exhibits | 31 + 0 | 124,004 | 3 / 9 / 29 | 19 / 1 |
| Switchback | 21 + 2 | 84,082 | 7 / 9 / 19 | 3 / 1 |
| Relay Hall | 25 + 4 | 60,250 | 8 / 12 / 25 | 3 / 1 |
| Parcel Exchange | 32 + 3 | 34,164 | 7 / 10 / 26 | 2 / 1 |
| Fabrication | 21 + 4 | 53,684 | 4 / 8 / 22 | 6 / 1 |
| North Ridge | 26 + 1 | 108,978 | 8 / 13 / 25 | 2 / 1 |

Each batch gets one shared material and one rendering pass. The exhibit housings share their own finish. Retaining separate bounds allows the engine to cull shelves, branches, remote walls and props behind the viewer. The estimate precedes dynamic batching, stereo submission, occlusion and driver decisions. It excludes gameplay, people, original scenery, UI and particle renderers. These counts do not represent a complete Unity frame.

Among 1,275,797 first opaque hits, 36.0% used finishes with no reflection and 16.4% needed no base grain sample. In a second pass, 32.1% and 14.5% respectively of 39,647 fully occupied 8×4 screen regions qualified across the entire region. Actual GPU wave size and raster order vary. The updated shader branches around those operations, calculates texture derivatives before branching and preserves the separate snow micrograin. Integer cubic and quartic angular terms now use direct products. A half-precision comparison over 65,536 input values found a maximum contribution difference under 0.03 on a 0–255 scale.

Both the Places and PracticeQA glslang preflights passed 48 stage checks each using installed headers and Metal, D3D11, Vulkan and GLES3 definitions. The inspected Vulkan stereo variant put the base grain read and reflection math inside their branches. A GPU profiler is still needed to assess divergence and driver optimization.

## Independent compression check

The [atlas check](../../../../scripts/Places/check_atlases.py) validates all import links and computes block storage including the smallest mip levels. With `--encode`, it encodes and decodes the original RGB data through BC7 slow and ASTC LDR thorough, measuring absolute channel error in 8-bit code values. The mip comparison uses independent box-filtered levels down to 4×4. The face-only comparison masks original-resolution charts from the actual FBX irradiance UVs, excluding blank gutters. Unity may use a different encoder or mip filter.

| Atlas | RMS across levels, BC7 / ASTC | RMS at mapped source texels, BC7 / ASTC |
|---|---:|---:|
| Gallery | 0.389 / 0.284 | 0.417 / 0.292 |
| Exhibit | 0.211 / 0.157 | 0.251 / 0.177 |
| Switchback | 0.285 / 0.217 | 0.299 / 0.219 |
| Relay Hall | 0.319 / 0.241 | 0.334 / 0.244 |
| Parcel Exchange | 0.338 / 0.254 | 0.343 / 0.248 |
| Fabrication | 0.321 / 0.245 | 0.329 / 0.242 |
| North Ridge | 0.372 / 0.299 | 0.327 / 0.245 |

Every high-quality round trip had a 99.9th percentile error at or below 3/255. The 99th percentile on steep luminance edges stayed at or below 4/255. Compression remains lossy. Two useful stress checks on North Ridge are the west lookout bench near world (−5.61, 0.50, −25.22), where the reference BC7 block changed one texel from RGB (100, 108, 119) to (99, 103, 109), and snow just south of the ski return at (9.26, 0, 2.75), where ASTC changed (111, 111, 110) to (104, 107, 112). These are raw light values before tinting and filtering. Review them at grazing angles in the headset. The same ridge test with faster BC7 and medium ASTC presets returned RMS errors of 0.422 and 0.351.

## Test tools and provenance

The optional codecs ran offline from an ignored test folder. No codec binaries, copies of third-party code or generated compressed textures ship with the simulation. The local macOS ARM wheels were fetched from the listed PyPI projects. The checks verified each archive against its published SHA-256 and each payload against the wheel record. The platform-specific hashes below are for this test run.

| Package | Wheel | SHA-256 |
|---|---|---|
| [ispc-texcomp 1.0.1](https://pypi.org/project/ispc-texcomp/1.0.1/) | `ispc_texcomp-1.0.1-cp311-abi3-macosx_11_0_arm64.whl` | `ab35d1c4b602000d15b4daacd4c7aecd71f31dd550c60500bfcb4fe5bafce9a8` |
| [texture2ddecoder 1.0.6](https://pypi.org/project/texture2ddecoder/1.0.6/) | `texture2ddecoder-1.0.6-cp311-abi3-macosx_11_0_arm64.whl` | `ebb12555f8774a2e497c92803102224546abe4d9bb8d10c77c2f300f07ce6ed9` |
| [astc-encoder-py 0.1.12](https://pypi.org/project/astc-encoder-py/0.1.12/) | `astc_encoder_py-0.1.12-cp37-abi3-macosx_11_0_arm64.whl` | `b7fdd11d997610da9e64a91bb031a5e18f41cfd20315763019fb14227b461c85` |
| [archspec 0.2.9](https://pypi.org/project/archspec/0.2.9/) | `archspec-0.2.9-py3-none-any.whl` | `67351c3a1284f965d3c610ba0c1f793718c207ecb9b071779090372eb2884c6c` |

Rudolf Kolbe’s [ISPC wrapper](https://github.com/K0lb3/ispc_texcomp_py), [ASTC wrapper](https://github.com/K0lb3/astc-encoder-py) and [texture decoder](https://github.com/K0lb3/texture2ddecoder) use MIT terms. The relevant encoders are Intel’s [ISPC Texture Compressor](https://github.com/GameTechDev/ISPCTextureCompressor) under MIT and [Arm ASTC Encoder](https://github.com/ARM-software/astc-encoder) under Apache 2.0. The [decoder credits](https://pypi.org/project/texture2ddecoder/#license-credits) list the BCn and ASTC routines under MIT. [Archspec](https://github.com/archspec/archspec) supports MIT or Apache 2.0. These are validation tools, separate from the [artwork provenance](ArtSources.md).

## Unity follow-up

Use the texture Inspector to check format, mipmaps and estimated size on the selected target. Inspect the gallery entrance and the North Ridge overlook in Frame Debugger with the two eyes active, then compare the same camera positions using Memory Profiler and GPU timing. Look for signs of texture fallback, edge discoloration, grain shimmer and excessive additional passes on the original lit props. Unity and hardware captures remain pending.
