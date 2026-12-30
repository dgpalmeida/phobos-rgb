using Phobos;
using System.Buffers.Binary;

internal static class PhysicalChecks
{
    sealed class SimulatedMars : IMarsReports
    {
        public readonly List<byte[]> Sent = [];
        public bool InvalidHeader, FailData, WrongSum, NoAck;
        int reads;
        int total;
        public void Send(byte[] data)
        {
            Sent.Add(data);
            if (Sent.Count>=4 && Sent.Count<=18)
            {
                if (FailData) throw new IOException("desconectado");
                total += data.Sum(b=>(int)b);
            }
        }
        public byte[] Receive()
        {
            var b = new byte[64];
            switch(++reads)
            {
                case 1: b[0]=4; b[1]=5; b[3]=1; break;
                case 2: new byte[]{64,128,0,0,81,9,198,22,0,1}.CopyTo(b,0); if(InvalidHeader) b[0]++; break;
                case 3: break;
                case 4: case 6:
                    b[0]=4; b[1]=2; b[3]=1;
                    int sum = reads==4 ? (InvalidHeader?504:503) : total+(WrongSum?1:0);
                    BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(4),sum);
                    break;
                case 5: b[0]=4; b[1]=10; b[3]=(byte)(NoAck?0:1); break;
                default: throw new InvalidOperationException();
            }
            return b;
        }
    }
    public static void Run(Action<bool,string> check)
    {
        var scene = Scene.Default;
        var link = new SimulatedMars();
        MarsLighting.Transfer(link,null);
        check(link.Sent.Count==2 && link.Sent[0][1]==5 && link.Sent[1][1]==2, "consulta sem gravação de perfil");
        var fixedScene = scene.Uniform(0x123456);
        link = new SimulatedMars();
        MarsLighting.Transfer(link,fixedScene);
        check(link.Sent.Count==19 && link.Sent[2][1]==10 && link.Sent[2][8]==15 &&
            link.Sent[17][0]==128 && link.Sent[17][62]==170 && link.Sent[17][63]==85, "sequência única de gravação");
        var data = link.Sent.Skip(3).Take(15).SelectMany(x=>x).ToArray();
        check(KeyCap.All.All(k=>data.AsSpan(320+4*MarsLighting.Slot(k.Id),4).SequenceEqual(new byte[]{128,18,52,86})), "ordem RGB das teclas e da faixa");
        foreach(var pair in new[]{(new SimulatedMars{InvalidHeader=true},2),(new SimulatedMars{NoAck=true},3),
            (new SimulatedMars{FailData=true},4),(new SimulatedMars{WrongSum=true},19)})
        {
            bool failed = false;
            try { MarsLighting.Transfer(pair.Item1,scene); } catch(IOException){ failed=true; }
            check(failed && pair.Item1.Sent.Count==pair.Item2,"abortar sem repetição no envio " + pair.Item2);
        }
        var wave = MarsLighting.Encode(scene,true);
        var breath = MarsLighting.Encode(scene with {Layers=[Layer.Create(Effect.Respiração)]},true);
        check(wave[896]==5 && breath[896]==1 && breath[1]==0x72 && breath[2]==0x45 && breath[3]==0xff, "seletor nativo experimental simulado");
        check(!MarsLighting.CanAnimate(scene with {Layers=[..scene.Layers, ..scene.Layers]}) && !MarsLighting.CanAnimate(fixedScene), "bloqueio de animação incompatível");

        var temp = Directory.CreateTempSubdirectory("phobos-check-");
        try
        {
            var lib = new ProfileLibrary(temp.FullName,temp.FullName);
            var sample = scene with {Name="Ação • Azul", Time=3.5};
            lib.Save(sample,false);
            check(lib.List().Single()==sample.Name && ProfileLibrary.Read(lib.PathFor(sample.Name)).Time==3.5, "biblioteca e Unicode");
            bool refused = false;
            try {lib.Save(sample,false);} catch(IOException){refused = true;}
            check(refused,"não substituir sem confirmação");
            lib.Save(sample with {Time=6}, true);
            var other = temp.CreateSubdirectory("outra");
            lib.Choose(other.FullName);
            check(new ProfileLibrary(temp.FullName,temp.FullName).Folder==other.FullName && lib.List().Length==0, "persistir pasta escolhida");
            bool unsafePath = false;
            try {lib.PathFor("../fora");} catch(InvalidDataException){unsafePath=true;}
            check(unsafePath,"recusar nome com separador");
        }
        finally {temp.Delete(true);}
    }
}
