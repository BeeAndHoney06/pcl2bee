using System.IO;
using NAudio.Wave;

namespace PCL;

internal static class ModSystemSound
{
    private static readonly string SoundDirectory = Path.Combine(AppContext.BaseDirectory, "Resources", "Sounds");

    public static void PlayTrash()
    {
        Play("Funk.wav");
    }

    public static void PlayWarning()
    {
        Play("Basso.wav");
    }

    private static void Play(string fileName)
    {
        try
        {
            var path = Path.Combine(SoundDirectory, fileName);
            if (!File.Exists(path))
                return;

            var output = new WaveOutEvent();
            var reader = new AudioFileReader(path);
            output.Init(reader);
            output.PlaybackStopped += (_, _) =>
            {
                output.Dispose();
                reader.Dispose();
            };
            output.Play();
        }
        catch
        {
            // System sounds are best-effort and must not interrupt launcher actions.
        }
    }
}