# SwarmUI-SideBySide

This [SwarmUI](https://github.com/mcmonkeyprojects/SwarmUI) extension can save each generated image as a side-by-side comparison: the original image on the left, and the result on the right.

It is handy for img2img, inpainting, and image-edit workflows, where you want to see the before and after in a single file.

![Example output: the original photo of a cat on an open book on the left, and the edited result with the cat wearing a knitted hat on the right](example.webp)

*A single saved file. The original was supplied as a Prompt Image to an image-edit model with the prompt "The cat is wearing a silly hat".*

## Install

Clone into `src/Extensions/` of your SwarmUI, then restart (or run the update script, or use a `launch-dev` script).

## Use

Open the **Side By Side** parameter group and check **Side By Side Original**. It is off by default.

When it is on, the saved image is built like this:

- The original is the **Init Image**, or if there isn't one, the first **Prompt Image**. If there is neither, the output is left alone.
- The original is scaled to the same height as the generated image, keeping its own aspect ratio, and placed to the left of it. The generated image is not resized.
- If the scaled original would be more than twice as wide as the generated image, it is center-cropped to twice the generated image's width (it is still sized to the generated image's height).
- Swarm then saves the combined image as usual, in your configured format and with your configured metadata.

## Caveats

- Intermediate outputs, animations, and non-image outputs (video, audio) are skipped.
- Live previews shown while generating are not combined, only the final saved image.
- If the combined image can't be built, an error is logged and the original output is saved unchanged.
- It works by changing the image after generation and before saving, using the same event other post-processing extensions use, so it applies to any backend.

This extension makes no web connections.

## License

MIT, see `LICENSE`.
