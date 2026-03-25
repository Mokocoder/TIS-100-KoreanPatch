using System.IO;
using System.Reflection;

namespace Doorstop
{
    public static class Entrypoint
    {
        public static void Start()
        {
            var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            TIS100Korean.Translations.Load(Path.Combine(dir, "translations.json"));
            TIS100Korean.Patch.Apply(dir);
        }
    }
}
