using System.Drawing;

namespace RecognitionSystem
{
    // One loaded image (one recognition class)
    class LoadedImage
    {
        public string Path;
        public string Name;
        public int Width;
        public int Height;
        public int[,] Brightness;   // [row, column], values 0..255
        public Bitmap Preview;      // scaled picture for the window
    }
}