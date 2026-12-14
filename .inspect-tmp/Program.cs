using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

using var fs = File.OpenRead(args[0]);
using var pe = new PEReader(fs);
var md = pe.GetMetadataReader();

foreach (var th in md.TypeDefinitions)
{
    var t = md.GetTypeDefinition(th);
    var tn = md.GetString(t.Name);
    if (!tn.Contains(args[1])) continue;

    foreach (var mh in t.GetMethods())
    {
        var m = md.GetMethodDefinition(mh);
        if (m.RelativeVirtualAddress == 0) continue;

        var il = pe.GetMethodBody(m.RelativeVirtualAddress).GetILBytes();
        var refs = new List<string>();
        for (int i = 0; i < il.Length - 4; i++)
        {
            var tok = BitConverter.ToInt32(il, i + 1);
            if (il[i] == 0x72 && (tok >> 24) == 0x70)
            {
                refs.Add("'" + md.GetUserString(MetadataTokens.UserStringHandle(tok & 0xFFFFFF)) + "'");
                i += 4;
            }
            else if ((il[i] == 0x28 || il[i] == 0x6F) && (tok >> 24) == 0x0A)
            {
                var mr = md.GetMemberReference(MetadataTokens.MemberReferenceHandle(tok & 0xFFFFFF));
                refs.Add(md.GetString(mr.Name));
                i += 4;
            }
        }

        Console.WriteLine($"{tn}.{md.GetString(m.Name)}: {string.Join(", ", refs)}");
    }
}
