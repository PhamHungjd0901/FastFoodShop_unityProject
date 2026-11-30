# Customer experience on the existing NPC

The active `Restaurant_District1` scene now uses the existing Survivalist NPC and
the original pedestrian walking controller. A pedestrian transfers its visual
into the shop customer, retaining its appearance.

Customers walk to their order position, gesture and say their requested menu
items in a world-space bubble. Each visit receives a random 20–50 seconds of
patience. The countdown begins after the spoken order; accepting it through the
existing order counter or order staff prints the normal ticket and sends the
customer to a reserved, reachable chair. Ten dining chairs are configured.
Each chair stores its measured seat surface. The customer's seated body contact
is measured from its posed trouser mesh, including the pedestrian's individual
scale, so the body rests above the surface instead of sinking into the chair.

A complete meal stops the deadline. The customer stands up, returns to their
counter, collects all dishes and pays once. A timeout instead cancels the ticket,
shows a drawn angry icon, plays one small table tap if seated, stands up and walks
out. A customer without a seat reacts while standing. Seats and order slots are
released on exit, destruction and service reset.

## Authoring

- `CustomerAnimations.blend` contains the Blender animation workshop and actions.
- Run `create_customer_animations.py` in Blender to regenerate pose samples.
- Unity menu **Fast Food Prototype > Customers > Bake Blender Motions and
  Configure Scene** generates seven `.anim` assets against Unity's exact bind
  transforms. It backs up the scene to `Temp/CustomerExperienceBackups` first.
- Clips, configuration and source samples are in `Assets/_Game/Customers`.
- These authored bone curves target this existing rig. A new NPC rig needs
  rebaking or retargeting before using these clips.

## Play Mode integration check

Choose **Fast Food Prototype > Customers > Run Customer Experience Playtest**.
The check disables player save loading/writing, freezes the game-day clock, and
pauses staff work for the test. It exercises actual navigation, speech, printed
orders, chair reservation, countdown, timeout cancellation, angry table tap,
stand-up, exit, successful pickup, revenue and resource cleanup.

It pauses at `Seated preview` and `Angry preview`. Call `Resume()` on the
`CustomerExperienceTestRunner` through the Unity MCP, or set `Time.timeScale`
back to 3, to continue. The final report is written to
`Temp/CustomerExperiencePlaytest/results.txt`. Stop Play Mode afterward to restore
the normal scene configuration. Tests only compile in the Unity Editor.
