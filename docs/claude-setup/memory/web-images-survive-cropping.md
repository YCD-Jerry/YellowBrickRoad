---
name: web-images-survive-cropping
description: Images for websites and social posts get cropped differently per device; keep the words and subject in a safe area and check real crops before passing
metadata:
  node_type: memory
  type: feedback
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-11-09T15:53:58.506Z
---

User, 2026-11-09: 「这种生成要放在网站上的图片，要注意不同设备可能会对图片本身造成的裁切。」

**Why:** covers, store art, link cards and web images are shown at different ratios on phone, desktop and in feeds. Text or a face at the edge gets cut.

**How to apply:** for any image meant for a site or post, write a safe area into the order. Before passing it, make a sheet of its real crops (5:2, 16:9, 1.91:1, and phone width around 400 px) and check that words stay whole and readable and the subject survives. Applies to X, Steam, itch, the web loader and link previews.

The art pipeline's sheet maker: `SourceArt/tools/crop_sheet.py <image> <out.jpg>` (centred 5:2, 16:9 and 1.91:1 crops, plus the whole image at a true 400 px wide).
