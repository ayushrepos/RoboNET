RoboNET hero slideshow
======================

The home page hero slideshow reads every supported file in the `slides`
folder next to this file, in alphabetical order. No code changes needed.

Supported:
  Images  .jpg .jpeg .png .webp .gif
  Video   .mp4 .webm   (muted, plays once, then advances)

Default slides:
  slide-1.jpg  robot
  slide-2.jpg  drone
  slide-3.jpg  circuit board
  slide-4.jpg  Arduino board

To add, replace, or remove slides: drop files in `slides/` named like
`slide-5.jpg` or `slide-5.mp4`. Use zero-padded numbers (slide-05) if you
plan to have more than nine. The slideshow is full-width (about 8:3), so
wide images around 1600 x 600 px work best.
