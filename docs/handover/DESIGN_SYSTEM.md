# Iris design system

Use the [Mac product brief](../../macOS/PRODUCT.md), [design specification](../../macOS/DESIGN.md) and [brand spec](../../macOS/Documentation/brand-spec.md) alongside current source. The brand spec is a visual reference. Runtime values below come from Swift.

| Surface | Runtime design |
|---|---|
| Desktop and settings | IrisDesign uses system type. Neutral canvas/sidebar/surface/control values are .078/.105/.135/.19. Primary text is RGB .96/.96/.97, secondary .69/.69/.72, with a higher contrast variant. Settings groups use 20 pt padding, 16 pt radius and 17 pt semibold headings. Main capsule buttons use 13 pt semibold, 18×11 pt padding and 1 pt outline. Use consistent control families. |
| Accent | Apricot default (.91/.72/.54 RGB), Sage (.67/.76/.65), Ice (.66/.82/.88), Ocean (.38/.68/1), Rose (1/.57/.66), Lilac (.75/.63/1), Sunshine (1/.83/.35), and a custom hue. Preserve semantic status contrast regardless of accent. |
| Avatar | IrisAvatar and AvatarMotion use paired capsules, eye widths .20×size, eye height .35×size multiplied by openness, centers ±.18×size. Desktop body is black, 1.375×1.125×size. Keep the face anchored and its size stable between empty and active chat. Pose blend .58 s. Blink about every 5 s, with 75 ms close, 30 ms hold, 165 ms reopen. |
| Notch | NotchAppearance uses 10 pt shoulders, 26 pt lower radius by default. Collapsed stays dark and aligned to the screen edge. Expanded tint tops out at 10%; keep the dark top continuous. Exterior glow executing/waiting/paused strengths .84/.50/.25, 6.8 s breathing period, .28 s transition. Terminal and idle states clear the glow. IrisViews expansion spring response .32, damping .9. |
| Floating and pointer | FloatingAvatarGlow uses 22% accent halo, 8 pt blur and 2 pt downward offset. IrisComputerCursor is a rounded, accent-outlined 46×46 pt visual arrow in a click-through overlay. Entry/exit about 160/180 ms, travel 100–230 ms, brief press and ripple. Keep pointer feedback visible without a nearby status box. |
| Attention | Use Iris's eyes to request attention. Permission waiting has a distinct expression and should take priority over routine activity. Use explanatory text and accessible focus in the associated prompt. Align prompts with their relevant surface, preserve keyboard/Escape access, and avoid covering the target. |
| Accessibility | AssistantSupportSettings provides motion and contrast controls, response text size 15–23 pt and typed replies read aloud. Respect system Reduce Motion and native accessibility semantics. Intentional dark panels coexist with system controls. Manual light-mode, keyboard and VoiceOver acceptance remains open. |

Use a native top-edge capsule and platform fonts/icons on Windows. Carry over the silhouette, warm accent and purposeful motion. Match geometry in logical units and translate the target point at the OS adapter boundary. [Windows UI guidelines](../windows/WINDOWS_UI_GUIDELINES.md)
