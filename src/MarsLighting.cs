using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Checks")]

namespace Phobos;

public static class MarsLighting
{
    static byte[] Command(byte op, byte blocks = 0)
    {
        var data = new byte[64];
        data[0]=4;
        data[1]=op;
        data[8]=blocks;
        return data;
    }
    static byte[] Query(IMarsReports link, byte op, byte blocks, int delay)
    {
        link.Send(Command(op,blocks));
        Thread.Sleep(delay);
        var answer = link.Receive();
        if (answer.Length!=64 || answer[0]!=4 || answer[1]!=op || answer[3]!=1)
            throw new IOException($"Confirmação inválida do Mars ({op:X2}).");
        return answer;
    }
    static void Verify(IMarsReports link, byte[] data)
    {
        var result = Query(link,2,0,15);
        int expected = data.Sum(b=>(int)b);
        int actual = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(4));
        if (expected!=actual)
            throw new IOException($"Soma divergente. Esperada {expected}, recebida {actual}.");
    }
    internal static void Identify(IMarsReports link)
    {
        Query(link,5,2,15);
        Thread.Sleep(15);
        byte[] a = link.Receive();
        Thread.Sleep(15);
        byte[] b = link.Receive();
        if (a.Length!=64 || b.Length!=64) throw new IOException("Identificação incompleta.");
        Verify(link,[..a,..b]);
        if (a is not [0x40,0x80,0,0,0x51,0x09,0xc6,0x16,0,1,..])
            throw new IOException("Resposta de uma revisão desconhecida.");
    }

    // The LED strip occupies the free left/right matrix columns. Three
    // numeric keypad keys move into the last row to free those positions.
    internal static int Slot(int id) => id switch {
        >=129 and <=136 => (id-129)*18,
        >=137 and <=143 => (id-137)*18+17,
        >=86 and <=88 => id+54,
        _ => id
    };

    static void Rgb(byte[] data,int offset,int color)
    {
        data[offset]=(byte)(color>>16);
        data[offset+1]=(byte)(color>>8);
        data[offset+2]=(byte)color;
    }

    public static bool CanAnimate(Scene scene) =>
        scene.Brightness > 0 && scene.Layers is [{ Visible:true, Opacity:1, Effect:Effect.Onda or Effect.Respiração } l]
        && l.Mask.Length == KeyCap.All.Length;

    internal static byte[] Encode(Scene scene, bool native = false)
    {
        var data = new byte[15*64];
        // Five effect presets, nine blocks of RGB cells, one mode selector.
        int[] modes = [1,3,4,5,8];
        int[] palette = [0xff0000,0xff00ff,0x00ff00,0xffff00,0x0000ff];
        for (int i=0;i<modes.Length;i++)
        {
            int offset = i*64;
            data[offset]=(byte)modes[i];
            data[offset+62]=5;
            data[offset+63]=(byte)(i==2 ? 0 : 3);
            if (i==2) Rgb(data,offset+1,0xff0000);
            if (i is 0 or 4)
                for (int j=0;j<5;j++) Rgb(data,offset+1+j*3,palette[j]);
        }
        data[256+60]=1;
        data[256+61]=1;
        var colors = new int[144];
        Engine.Render(scene,scene.Time,colors);
        for (int i=0;i<144;i++) data[320+i*4]=0x80;
        foreach(var key in KeyCap.All) Rgb(data,321+Slot(key.Id)*4,colors[key.Id]);
        data[896]=0x80;
        data[897]=5;
        if (native)
        {
            if (!CanAnimate(scene)) throw new InvalidOperationException("Perfil incompatível com animação nativa.");
            var layer = scene.Layers[0];
            // Five discrete firmware levels. The actual timing and orientation
            // are still experimental. No additional traffic after this write.
            byte level = (byte)Math.Clamp(Math.Round(scene.Brightness * 5),1,5);
            byte rate = (byte)Math.Clamp(3 + Math.Round(Math.Log2(layer.Speed)),1,5);
            bool wave = layer.Effect == Effect.Onda;
            int slot = wave ? 192 : 0;
            if (wave)
            {
                int direction = (int)Math.Round(layer.Angle / 90) % 4;
                data[slot+61] = new byte[] {2,3,1,0}[direction];
            }
            else
            {
                for (int i=0;i<5;i++) Rgb(data,1+i*3,layer.A);
            }
            data[slot+62]=level;
            data[slot+63]=rate;
            data[896]=data[slot];
        }
        data[958]=0xaa;
        data[959]=0x55;
        return data;
    }

    internal static void Transfer(IMarsReports link, Scene? scene, bool native = false)
    {
        byte[]? image = scene is null ? null : Encode(scene,native);
        Identify(link);
        if (image is null) return;
        // One transaction per explicit confirmation. Never retry a flash write.
        Query(link,0x0a,15,55);
        for (int pos=0;pos<image.Length;pos+=64)
        {
            link.Send(image[pos..(pos+64)]);
            Thread.Sleep(8);
        }
        Verify(link,image);
    }
    public static void Run(Scene? snapshot, bool native = false)
    {
        using var mutex = new Mutex(false, @"Local\PhobosRGB.MarsLighting");
        try { if (!mutex.WaitOne(0)) throw new IOException("Outra operação do Phobos está em andamento."); }
        catch (AbandonedMutexException) { mutex.ReleaseMutex(); throw new IOException("Operação anterior interrompida. Confira a conexão."); }
        try
        {
            var genesis = Process.GetProcessesByName("HyperX Genesis");
            foreach(var p in genesis) p.Dispose();
            if(genesis.Length!=0) throw new IOException("Feche o HyperX Genesis antes de usar o Mars.");
            using var link = new MarsHid();
            Transfer(link,snapshot,native);
        }
        finally { mutex.ReleaseMutex(); }
    }
}
