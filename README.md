# IAMPOPO Auto Pipeline Adapter (Built-in / URP / HDRP)

Zero-dependency **MIT-licensed** Unity Editor utility that detects the active Render Pipeline (**Built-in Standard**, **URP**, or **HDRP**) via reflection and automatically upgrades materials, PBR texture assignments, scene lights, and cameras without pink shaders or compile errors.

## Features

- **Zero External Dependencies:** Uses runtime `Type.GetType(...)` lookup for URP/HDRP light and camera data components — safe to drop into any Unity 2022.3 LTS or Unity 6 project regardless of which SRP packages are installed.
- **Preserves Existing PBR Texture Maps:** Transfers existing Albedo (`_MainTex` / `_BaseMap` / `_BaseColorMap`), Normal (`_BumpMap` / `_NormalMap`), Metallic/Smoothness/Mask, Occlusion, and Emission maps cleanly across Built-in, URP, and HDRP shaders, with sibling `*_Albedo`, `*_Normal`, `*_MetallicSmoothness`, `*_AO`, and `*_Emissive` fallback lookup.
- **Menu Actions & Auto-Import:**
  - `Tools -> IAMPOPO Studio -> Auto Pipeline Adapter -> Upgrade Selected Folder (Built-in, URP, HDRP)`
  - `Tools -> IAMPOPO Studio -> Auto Pipeline Adapter -> Upgrade All Assets Materials`
  - `Tools -> IAMPOPO Studio -> Auto Pipeline Adapter -> Toggle Auto-Run On Import`

## Installation (Unity Package Manager Git URL)

1. Open **Window -> Package Manager** in Unity.
2. Click **`+` -> Add package from git URL...**
3. Paste:
   ```text
   https://github.com/IAMPHO/unity-auto-pipeline-adapter-free.git
   ```

---

## 7 FREE Indie Game Dev Starter Packs (Fab Marketplace)

Tested cleanly with this adapter — free for indie games, prototypes, and game jams:

1. **Free PBR Materials & UI Starter Pack (26 Assets):** https://www.fab.com/listings/ee9c6b17-d1c5-4fb2-be79-bf93773c4893
2. **Free Modern Interior & Street 3D Props (8 Stylized Props):** https://www.fab.com/listings/ca2c62a8-ff1c-42d1-84bf-b16b04add414
3. **Free Modular Building & Props Kit:** https://www.fab.com/listings/61a52842-32f6-44ad-9ec2-82957d4304fa
4. **Free Foliage & Botanical 3D Pack:** https://www.fab.com/listings/cd3fd797-0a95-4c30-a1de-b0ea83a9b2ac
5. **Free Stylized VFX Flipbooks Starter:** https://www.fab.com/listings/d55c867c-a4d5-48a9-bee4-a6482ed930ab
6. **Free Game HUD & Icon Starter Kit:** https://www.fab.com/listings/70ebd354-5bea-4e65-a97f-2e9d254ee1c2
7. **Free Indie Dev Essentials Pack:** https://www.fab.com/listings/62d2f0b4-a50a-4bdb-8efe-bad85b109840

## Studio Storefronts & Showcases

- **Fab Marketplace Storefront (95+ Packs):** https://www.fab.com/sellers/NITIPHAT%20BOONLUE
- **Unity Asset Store Publisher:** https://assetstore.unity.com/publishers/165256
- **itch.io Studio Page:** https://iampopo.itch.io/
- **YouTube Showcases & Tutorials:** https://www.youtube.com/@IAMPOPOStudio

## License

MIT License — see [LICENSE](LICENSE).
