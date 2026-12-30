# Paper Boat to Glider

An original Glyphkind short. A paper boat drifts toward a waterfall. Its creases open into wings just before the drop.

## Build the animation

On Windows, install FFmpeg, Python with NumPy, and an OpenCL GPU driver. Open Windows PowerShell in this folder and run:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File build.ps1
```

This generates the OpenCL instance and spray caches, renders original stereo effects, and exports the vertical MP4. Change the hull and glider vertices in `Render.cs` to experiment with the fold design.

## The eleven techniques

| Technique | How it is used |
|---|---|
| Procedural modeling | The hull and wings share indexed vertices, with the crease polygons moving between authored poses. |
| Displacement | Layered sine displacements shape the cliff edge and moving surface currents. |
| GPU instancing | OpenCL generates repeated surface-mark instance placements for CPU rasterization. |
| PBR materials | A compact GGX and Fresnel approximation sets the paper’s grazing highlights. The paper faces use art-directed gradients. |
| Shadow mapping | The hull casts a sampled shadow mask on the water receiver. This is a boat-specific approximation. |
| Image-based lighting | The paper tint samples the generated sky backdrop. |
| Slope masking | Neighboring cliff-edge samples determine where the lighter rock color is visible. |
| Volumetric lighting | A shaft of light crosses the canyon mist. |
| Raymarching | The mist pass accumulates scattering and transmittance across 18 depth steps. |
| GPU particles | OpenCL advances the waterfall spray positions and lifetimes. |
| Procedural destruction | The accelerating boat breaks its surface wake into fading foam fragments. |

