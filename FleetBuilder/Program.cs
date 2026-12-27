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
 var pack=new byte[6891520];
 layout.AsSpan(0,1536).CopyTo(pack);layout.AsSpan(1536,512).CopyTo(pack.AsSpan(4096));
 Resource("rt_glass.rpf").CopyTo(pack,6799360);
 var cars=new Dictionary<string,string>{{"premier","rtprem"},{"primo","rtprimo"},{"asea","rtasea"}};
 var meta=XDocument.Load(Path.Combine(source,"vehicles.meta"));
 var items=meta.Root.Element("InitDatas");
 var originals=items.Elements().ToArray();
 items.RemoveNodes();meta.Root.Element("txdRelationships")?.RemoveNodes();
 foreach(var pair in cars){
  var item=new XElement(originals.Single(x=>string.Equals((string)x.Element("modelName"),pair.Key,StringComparison.OrdinalIgnoreCase)));
  item.Element("modelName").Value=pair.Value;
  item.Element("txdName").Value=pair.Value;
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
 using var xml=new MemoryStream();
 meta.Save(xml);
 Store(xml.ToArray(),1536,2224);
 for(int j=1;j<=9;j++){
  int k=4096+16+16*j;
  int at=4096+176+BitConverter.ToUInt16(pack,k);
  var name=Encoding.ASCII.GetString(pack,at,Array.IndexOf(pack,(byte)0,at)-at);
  var id=name.Split('_','.')[0];
  string input=cars.Single(x=>x.Value==id).Key+name.Substring(id.Length);
  using var recipe=new BinaryReader(new DeflateStream(File.OpenRead(Path.Combine(root,"Models",input+".edit")),CompressionMode.Decompress));
  var export=File.ReadAllBytes(Path.Combine(source,input));
  using var raw=new MemoryStream();
  raw.Write(export,0,16);
  using(var z=new DeflateStream(new MemoryStream(export,16,export.Length-16),CompressionMode.Decompress))z.CopyTo(raw);
  var original=raw.ToArray();
  if(!SHA256.HashData(original.AsSpan(16)).SequenceEqual(recipe.ReadBytes(32)))throw new InvalidDataException("Unsupported model or texture revision: "+input);
  // Positive runs refer to bytes in the player's export. Negative runs supply custom edits.
  int size=recipe.ReadInt32();
  if(size<16||size>16777216)throw new InvalidDataException("Invalid edit size");
  var bytes=new byte[size];
  for(int pos=0;pos<size;){
   int run=recipe.ReadInt32();
   if(run==0||Math.Abs(run)>size-pos)throw new InvalidDataException("Invalid edit run");
   if(run>0)Buffer.BlockCopy(original,recipe.ReadInt32(),bytes,pos,run);
   else recipe.BaseStream.ReadExactly(bytes.AsSpan(pos,-run));
   pos+=Math.Abs(run);
  }
  int start=4096+512*(BitConverter.ToInt32(pack,k+5)&0x7fffff);
  Store(bytes,start,BitConverter.ToInt32(pack,k+2)&0xffffff,16);
  Console.WriteLine(input+" -> "+name);
 }
 if(Convert.ToHexString(SHA256.HashData(pack))!="2426E1E0D78691D63FD94AB5A9C8E6C5268FA9B7B552CBFDCB2CD5D990B8F7D5")
  throw new InvalidDataException("Fleet verification failed. No archive written.");
 Directory.CreateDirectory(output);
 using(var file=new FileStream(target,FileMode.CreateNew,FileAccess.Write))file.Write(pack);
 Console.WriteLine("Verified "+target);
 return 0;
}catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
