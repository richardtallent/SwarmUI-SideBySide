using ImageMagick;
using SwarmUI.Core;
using SwarmUI.Media;
using SwarmUI.Text2Image;
using SwarmUI.Utils;

namespace rtcja.SideBySide;

/// <summary>Extension that, on request, replaces a generated image with a side-by-side of the source image (Init Image, else first Prompt Image) and the result.</summary>
public class SideBySideExtension : Extension
{
    /// <summary>Max width of the source panel, as a multiple of the generated image's width.</summary>
    public const int MaxSourceWidthFactor = 2;

    /// <summary>The checkbox parameter that turns the side-by-side output on.</summary>
    public static T2IRegisteredParam<bool> SideBySideParam;

    /// <summary>The parameter group the checkbox lives in.</summary>
    public static T2IParamGroup SideBySideGroup;

    /// <inheritdoc/>
    public override void OnInit()
    {
        SideBySideGroup = new("Side By Side", Toggles: false, Open: false, OrderPriority: -4);
        SideBySideParam = T2IParamTypes.Register<bool>(new("Side By Side Original",
            "If checked, the saved image is the result with the original (Init Image, or else the first Prompt Image) to its left, scaled to the result's height.\nIf the scaled original is wider than twice the result's width, it is center-cropped to that width.\nSkipped when there is no source image, or for intermediate, animated, or non-image outputs.\nNote: if you reuse the saved image as an input, it is the combined image.",
            "false", IgnoreIf: "false", Group: SideBySideGroup, OrderPriority: 0));
        T2IEngine.PostGenerateEvent += OnPostGenerate;
    }

    /// <summary>Picks the source image: the Init Image, else the first Prompt Image, else null.</summary>
    public static ImageFile GetSource(T2IParamInput input)
    {
        if (input.TryGet(T2IParamTypes.InitImage, out Image init) && init is not null)
        {
            return init;
        }
        if (input.TryGet(T2IParamTypes.PromptImages, out List<Image> prompts) && prompts is not null && prompts.Count > 0)
        {
            return prompts[0];
        }
        return null;
    }

    /// <summary>Replaces the generated image with the side-by-side composite, when requested and possible. On any failure, the original output is kept.</summary>
    public static void OnPostGenerate(T2IEngine.PostGenerationEventParams args)
    {
        if (!args.UserInput.Get(SideBySideParam, false) || args.File is not ImageFile output)
        {
            return;
        }
        if (args.UserInput.ExtraMeta.ContainsKey("intermediate"))
        {
            return;
        }
        ImageFile source = GetSource(args.UserInput);
        if (source is null)
        {
            return;
        }
        try
        {
            MagickImageCollection outFrames = output.ToMagickFrames;
            MagickImageCollection srcFrames = source.ToMagickFrames;
            if (outFrames.Count != 1)
            {
                return;
            }
            IMagickImage<ushort> outImg = outFrames[0];
            int outW = (int)outImg.Width;
            int outH = (int)outImg.Height;
            // Source is the first frame only (a clone, as the cached frames are shared and must not be edited).
            using IMagickImage<ushort> left = srcFrames[0].Clone();
            int leftW = Math.Max(1, (int)Math.Round((double)left.Width * outH / left.Height));
            left.Resize(new MagickGeometry((uint)leftW, (uint)outH) { IgnoreAspectRatio = true });
            int maxW = outW * MaxSourceWidthFactor;
            if (leftW > maxW)
            {
                // Center-crop the width only; height already matches the result.
                left.Crop(new MagickGeometry((leftW - maxW) / 2, 0, (uint)maxW, (uint)outH));
                left.ResetPage();
                leftW = maxW;
            }
            using MagickImage canvas = new(MagickColors.Transparent, (uint)(leftW + outW), (uint)outH);
            canvas.Composite(left, 0, 0, CompositeOperator.Over);
            canvas.Composite(outImg, leftW, 0, CompositeOperator.Over);
            byte[] png = ImageFile.MagickImageToPngBytes(canvas);
            // Swap the bytes in place (the event cannot replace the file object), and drop the decode cache so it matches the new bytes.
            lock (output)
            {
                output.RawData = png;
                output.Type = MediaType.ImagePng;
                output._CacheMagick = null;
            }
        }
        catch (Exception ex)
        {
            Logs.Error($"[SideBySide] Failed to build side-by-side image, keeping original output: {ex.ReadableString()}");
        }
    }
}
