using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PLCLib
{
    /// <summary>
    /// Error code of PLC.
    /// </summary>
    public enum PLCErrorCode
    {
        /// <summary>
        /// No error.
        /// </summary>
        None,

        /// <summary>
        /// Connection error.
        /// </summary>
        ConnectError,

        /// <summary>
        /// Data sending error.
        /// </summary>
        SendError,

        /// <summary>
        /// Data receiving error.
        /// </summary>
        ReceiveError,

        /// <summary>
        /// Data checking error.
        /// </summary>
        DataError
    }

    public enum PLCState
    {
        Close,
        Ready,
        Pumping,
        Deposit,
        Venting
    }

    public static class PLCStateExtension
    {
        public static void Open(this PLCState state, PLCContext context)
        {
            if (state == PLCState.Close)
            {
                context.Open();
                context.ChangeState(PLCState.Ready);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Open(): invalid action.", CoaterLib.DeviceType.PLC);
            }
        }

        public static void Close(this PLCState state, PLCContext context)
        {
            if (state == PLCState.Ready || state == PLCState.Pumping)
            {
                context.Close();
                context.ChangeState(PLCState.Close);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Close(): invalid action.", CoaterLib.DeviceType.PLC);
            }
        }

        public static void Pump(this PLCState state, PLCContext context, bool skip)
        {
            if (state == PLCState.Ready)
            {
                if (skip)
                {
                    context.ChangeState(PLCState.Pumping);
                }
                else
                {
                    context.Pump();
                    context.ChangeState(PLCState.Pumping);
                }
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Pump(): invalid action.", CoaterLib.DeviceType.PLC);
            }
        }

        public static void Vent(this PLCState state, PLCContext context)
        {
            //if (state == PLCState.Pumping)
            //{
            //}
            //else
            //{
            //    //CoaterLib.VCUtils.Log(state.ToString() + " -> Vent(): invalid action.", CoaterLib.DeviceType.PLC);
            //}
            context.Vent();
            context.ChangeState(PLCState.Ready);
        }

        public static void Start(this PLCState state, PLCContext context)
        {
            if (state == PLCState.Pumping)
            {
                context.ChangeState(PLCState.Deposit);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Start(): invalid action.", CoaterLib.DeviceType.PLC);
            }
        }

        public static void Stop(this PLCState state, PLCContext context)
        {
            if (state == PLCState.Deposit)
            {
                context.ChangeState(PLCState.Pumping);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Stop(): invalid action.", CoaterLib.DeviceType.PLC);
            }
        }

        public static void Setup(this PLCState state, PLCContext context, double[] parameters)
        {
            if (state == PLCState.Pumping || state == PLCState.Ready)
            {
                context.UpdatePLCParameters(parameters);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Setup(): invalid action.", CoaterLib.DeviceType.PLC);
            }
        }
    }

    public class PLCStateEventArgs : EventArgs
    {
        public PLCStateEventArgs(PLCState newState)
        {
            State = newState;
        }

        public PLCState State { get; set; }
    }

    /// <summary>
    /// Represents a generic PLC device.
    /// </summary>
    public interface IPLC
    {
        event EventHandler<PLCStateEventArgs> StateChange;

        bool IsPLCOpen { get; }

        /// <summary>
        /// Opens a new PLC connection.
        /// </summary>
        void OpenPLC();

        /// <summary>
        /// Closes the connection.
        /// </summary>
        void ClosePLC();

        void PLCPump(bool skip);

        void PLCVent();

        void StartPLC();

        void StopPLC();

        void SetupPLC(double[] parameters);

        /// Sets the error handler.
        /// </summary>
        /// <param name="handler">The handler to handle error.</param>
        void SetErrorHandler(Action<Enum, string> handler);

        void Open();

        void Close();

        void Pump();

        void Vent();

        void UpdatePLCParameters(double[] parameters);

        double GetChamberVacuum();
        double GetPolycoldTemp();
        double GetRotateSpeed();
        double GetHeaterTemp();
        double GetChamberGasFlow();
        double GetO2Flow();
        double GetArFlow();
        int GetPumpTime();
        int GetCruciblePosition(int gun);
        int GetCrucible1Position();
        int GetCrucible2Position();
        double GetEGunEmiCurrent(int gun);
        double GetGun1EmiCurrent();
        double GetGun2EmiCurrent();
        double GetBiasVoltage();
        double GetBiasCurrent();
        double GetBiasPower();

        void SetChamberGasFlow(double flow);
        void SetCruciblePosition(int gun, int position);
        void SetCrucible1Position(int position);
        void SetCrucible2Position(int position);
        void SetEGunSweep(int gun, int sweep);
        void SetGun1Sweep(int sweep);
        void SetGun2Sweep(int sweep);
        void SetEGunPower(int gun, double power);
        void SetGun1Power(double power);
        void SetGun2Power(double power);
        void SetBoatPower(double power);
        void SetBiasVoltage(double voltage);
        //void SetBiasCurrent(double current);
        //void SetBiasPower(double power);
        void SetPlcAlarm(int code);

        void SetConnChecktime(int sec);

        void EGunPowerOn();
        void EGunPowerOff();
        void EGunACCOn(int gun);
        void EGunFILOn(int gun);
        void EGunOff(int gun);
        void Gun1ACCOn();
        void Gun1FILOn();
        void Gun1Off();
        void Gun2ACCOn();
        void Gun2FILOn();
        void Gun2Off();
        void BoatS1On();
        void BoatS1Off();
        void BoatS2On();
        void BoatS2Off();
        void BoatS3On();
        void BoatS3Off();
        void BoatS4On();
        void BoatS4Off();
        void ShutterOpen(int shutter);
        void ShutterClose(int shutter);
        void Shutter1On();
        void Shutter1Off();
        void Shutter2On();
        void Shutter2Off();
        void Shutter3On();
        void Shutter3Off();
        void Shutter4On();
        void Shutter4Off();
        void Masker1On();
        void Masker1Off();
        void Masker2On();
        void Masker2Off();
        void ChamberGasOn(int channel);
        void ChamberGasOff(int channel);
        void IonSrcGasOn();
        void IonSrcGasOff();
        void BiasOn();
        void BiasOff();
        void ProcOn();
        void ProcOff();
        void ConnSignalOn();
        void ConnSignalOff();

    }
}
