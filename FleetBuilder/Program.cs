using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

// Offline builder. Only reads user-exported, unencrypted resources.
// This fixed layout is specific to the tested Enhanced sedans.
try {
 string root=AppContext.BaseDirectory;
 string source=Path.GetFullPath(args.Length>0?args[0]:Path.Combine(root,"Input"));
 string output=Path.GetFullPath(args.Length>1?args[1]:Path.Combine(root,"rtglass"));
 string target=Path.Combine(output,"dlc.rpf");
 if(File.Exists(target))throw new IOException("Output already exists. Choose a new output folder.");
 byte[] Resource(string name)=>File.ReadAllBytes(Path.Combine(root,"Models",name));
 var layout=Resource("layout.bin");
 var pack=new byte[6507520];
 layout.AsSpan(0,1536).CopyTo(pack);layout.AsSpan(1536,512).CopyTo(pack.AsSpan(4096));
 Resource("rt_glass.rpf").CopyTo(pack,6084608);
 var cars=new Dictionary<string,string>{{"premier","rtprem"},{"primo","rtprimo"},{"asea","rtasea"}};
 var meta=XDocument.Load(Path.Combine(source,"vehicles.meta"));
 var items=meta.Root.Element("InitDatas");
 var originals=items.Elements().ToArray();
 items.RemoveNodes();meta.Root.Element("txdRelationships")?.RemoveNodes();
 foreach(var pair in cars){
  var item=new XElement(originals.Single(x=>string.Equals((string)x.Element("modelName"),pair.Key,StringComparison.OrdinalIgnoreCase)));
  item.Element("modelName").Value=pair.Value;
  if(string.IsNullOrWhiteSpace(item.Element("audioNameHash").Value))item.Element("audioNameHash").Value=pair.Key.ToUpperInvariant();
  items.Add(item);
 }
 void Store(byte[] bytes,int start,int count,int skip=0){
  using var buffer=new MemoryStream();
  if(skip>0)buffer.Write(bytes,0,skip);
  using(var z=new DeflateStream(buffer,CompressionLevel.Optimal,true))z.Write(bytes,skip,bytes.Length-skip);
  if(buffer.Length!=count)throw new InvalidDataException("Resource size mismatch. Check your game exports and .NET 10 runtime.");
  buffer.ToArray().CopyTo(pack,start);
 }
 Store(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n"+meta.Root),1536,2218);
 for(int j=1;j<=6;j++){
  int k=4096+16+16*j;
  int at=4096+128+BitConverter.ToUInt16(pack,k);
  var name=Encoding.ASCII.GetString(pack,at,Array.IndexOf(pack,(byte)0,at)-at);
  var id=name.Split('_','.')[0];
  string input=cars.Single(x=>x.Value==id).Key+name.Substring(id.Length);
  var recipe=File.ReadAllLines(Path.Combine(root,"Models",input+".faces"));
  var export=File.ReadAllBytes(Path.Combine(source,input));
  using var raw=new MemoryStream();
  raw.Write(export,0,16);
  using(var z=new DeflateStream(new MemoryStream(export,16,export.Length-16),CompressionMode.Decompress))z.CopyTo(raw);
  var bytes=raw.ToArray();
  if(Convert.ToHexString(SHA256.HashData(bytes.AsSpan(16)))!=recipe[0])throw new InvalidDataException("Unsupported model revision: "+input);
  foreach(string token in recipe[1].Split(' ')){
   int i=16+int.Parse(token);
   // Collapse just the selected factory mirror triangles, retaining the housing.
   bytes.AsSpan(i,2).CopyTo(bytes.AsSpan(i+2,2));
   bytes.AsSpan(i,2).CopyTo(bytes.AsSpan(i+4,2));
  }
  int start=4096+512*(BitConverter.ToInt32(pack,k+5)&0x7fffff);
  Store(bytes,start,BitConverter.ToInt32(pack,k+2)&0xffffff,16);
  Console.WriteLine(input+" -> "+name);
 }
 if(Convert.ToHexString(SHA256.HashData(pack))!="1D01907ECD5DC9254367E5AC2EC0B03D216AD34C3D925D55E4194DAA15BFAE80")
  throw new InvalidDataException("Fleet verification failed. No archive written.");
 Directory.CreateDirectory(output);
 using(var file=new FileStream(target,FileMode.CreateNew,FileAccess.Write))file.Write(pack);
 Console.WriteLine("Verified "+target);
 return 0;
}catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
