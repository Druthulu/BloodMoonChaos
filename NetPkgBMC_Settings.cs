using System;
using System.Collections.Generic;

public class NetPkgBMC_Settings : NetPackage
{
    private ulong client_nextTriggerGameTime = ulong.MaxValue;
    private ulong client_nextBloodMoonWarningTime = ulong.MaxValue;
    private ulong client_endGameTime = ulong.MaxValue;
    //public bool client_recievedNextBloodMoon = false;

    public NetPkgBMC_Settings ToClient(ulong client_nextTriggerGameTime2, ulong client_nextBloodMoonTime2, ulong client_endGameTime2/*, bool client_recievedNextBloodMoon2*/)
    {
        this.client_nextTriggerGameTime = client_nextTriggerGameTime2;
        this.client_nextBloodMoonWarningTime = client_nextBloodMoonTime2;
        this.client_endGameTime = client_endGameTime2;
        //this.client_recievedNextBloodMoon = client_recievedNextBloodMoon2;
        return this;
    }

    public override void read(PooledBinaryReader _br)
    {
        this.client_nextTriggerGameTime = _br.ReadUInt64();
        this.client_nextBloodMoonWarningTime = _br.ReadUInt64();
        this.client_endGameTime = _br.ReadUInt64();
        //this.client_recievedNextBloodMoon = _br.ReadBoolean();
    }

    public override void write(PooledBinaryWriter _bw)
    {
        base.write(_bw);
        WriteUlong(_bw, this.client_nextTriggerGameTime);
        WriteUlong(_bw, this.client_nextBloodMoonWarningTime);
        WriteUlong(_bw, this.client_endGameTime);
        //WriteBool(_bw, this.client_recievedNextBloodMoon);
    }

    private void WriteUlong(PooledBinaryWriter bw, ulong value)
    {
        byte[] buf = BitConverter.GetBytes(value);
        if (!BitConverter.IsLittleEndian)
            Array.Reverse(buf); // this should fix the linux issue
        bw.Write(buf, 0, buf.Length);
    }

    /*
    private void WriteFloat(PooledBinaryWriter bw, float value)
    {
        byte[] buf = BitConverter.GetBytes(value);
        bw.Write(buf, 0, buf.Length);
    }*/
    /*
    private void WriteUlong(PooledBinaryWriter bw, ulong value)
    {
        byte[] buf = BitConverter.GetBytes(value);
        bw.Write(buf, 0, buf.Length);
    }
    */
    /*
    private void WriteBool(PooledBinaryWriter bw, bool value)
    {
        byte[] b = new byte[1];
        b[0] = (byte)(value ? 1 : 0);
        bw.Write(b, 0, 1);
    }*/

    public override void ProcessPackage(World _world, GameManager _callbacks)
    {
        //RZA_Utils.LOD("NetPkgRZA_DictSync ProcessPackage start");
        if (_world == null) return;
        if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
        {
            // Server shouldn't ever reciece this package, so we just log data
            Log.Out("[BloodMoonChaos] Netpackage sent");
        }
        else
        {
            Log.Out($"[BloodMoonChaos] Netpackage recieved");
            BloodMoonChaos.client_nextBloodMoonStartTime = this.client_nextTriggerGameTime;
            BloodMoonChaos.client_nextBloodMoonWarningTime = this.client_nextBloodMoonWarningTime;
            BloodMoonChaos.client_nextBloodMoonEndTime = this.client_endGameTime;
            /*
            var controller = GameManager.Instance.gameObject.GetComponent<BloodMoonChaosClient>();
            if (controller != null)
            {
                controller.nextTriggerGameTime = this.client_nextTriggerGameTime;
                controller.nextBloodMoonWarningTime = this.client_nextBloodMoonWarningTime;
                controller.endGameTime = this.client_endGameTime;
            }
            else
            {
                Log.Out("[BloodMoonChaos] Netpackge recieved, but failed to update client controller");
            }
            */
            //Log.Out($"[BloodMoonChaos] Netpackage recieved, (client_recievedNextBloodMoon) data current before update {BloodMoonChaos.client_recievedNextBloodMoon}, this should be false");
            BloodMoonChaos.client_recievedNextBloodMoon = true;
            //Log.Out($"[BloodMoonChaos] Netpackage recieved, (client_nextBloodMoonStartTime) data received: {this.client_nextTriggerGameTime} data written: {BloodMoonChaos.client_nextBloodMoonStartTime}");
            //Log.Out($"[BloodMoonChaos] Netpackage recieved, (client_nextBloodMoonTime) data received: {this.client_nextBloodMoonWarningTime} data written: {BloodMoonChaos.client_nextBloodMoonWarningTime}");
            //Log.Out($"[BloodMoonChaos] Netpackage recieved, (client_nextBloodMoonEndTime) data received: {this.client_endGameTime} data written: {BloodMoonChaos.client_nextBloodMoonEndTime}");
            /*
            (int dayStart, int hourStart, int minStart) = GameUtils.WorldTimeToElements(BloodMoonChaos.client_nextBloodMoonStartTime);
            Log.Out($"[BloodMoonChaos] dumping values on shceudle, blood moon starts on day:{dayStart} time:{hourStart}:{minStart}");
            (int dayWarn, int hourWarn, int minWarn) = GameUtils.WorldTimeToElements(BloodMoonChaos.client_nextBloodMoonWarningTime);
            Log.Out($"[BloodMoonChaos] dumping values on shceudle, blood moon starts on day:{dayWarn} time:{hourWarn}:{minWarn}");
            (int dayEnd, int hourEnd, int minEnd) = GameUtils.WorldTimeToElements(BloodMoonChaos.client_nextBloodMoonEndTime);
            Log.Out($"[BloodMoonChaos] dumping values on shceudle, blood moon starts on day:{dayEnd} time:{hourEnd}:{minEnd}");
            */
        }
    }

    public override int GetLength() => (8 + 8 + 8); // (now its uint64, 8bytes )(3x 4byte floats + 1 bool, removed bool)
}
