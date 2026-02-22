using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IonSrcLib
{
    /// <summary>
    /// Error code of IonSrc.
    /// </summary>
    public enum IonSrcErrorCode
    {
        /// <summary>
        /// No error.
        /// </summary>
        None,

        /// <summary>
        /// connection error.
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

    public enum IonSrcState
    {
        Close,
        Ready,
        BeamOn
    }

    public enum BeamState
    {
        BeamOff,
        DischargeOn,
        BeamOn
    }

    public static class IonSrcStateExtension
    {
        public static void Open(this IonSrcState state, IonSrcContext context)
        {
            if (state == IonSrcState.Close)
            {
                context.Open();
                context.ChangeState(IonSrcState.Ready);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Open(): invalid action.", CoaterLib.DeviceType.IonSrc);
            }
        }

        public static void Close(this IonSrcState state, IonSrcContext context)
        {
            if (state == IonSrcState.Ready)
            {
                context.Close();
                context.ChangeState(IonSrcState.Close);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Close(): invalid action.", CoaterLib.DeviceType.IonSrc);
            }
        }

        public static void Start(this IonSrcState state, IonSrcContext context)
        {
            if (state == IonSrcState.Ready)
            {
                context.SetBeam(1);
                context.ChangeState(IonSrcState.BeamOn);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Start(): invalid action.", CoaterLib.DeviceType.IonSrc);
            }
        }

        public static void Stop(this IonSrcState state, IonSrcContext context)
        {
            if (state == IonSrcState.BeamOn)
            {
                context.SetBeam(0);
                context.ChangeState(IonSrcState.Ready);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Stop(): invalid action.", CoaterLib.DeviceType.IonSrc);
            }
        }

        public static void Setup(this IonSrcState state, IonSrcContext context, double[] parameters)
        {
            if (state == IonSrcState.Ready)
            {
                context.UpdateIonSrcParameters(parameters);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Setup(double[]): invalid action.", CoaterLib.DeviceType.IonSrc);
            }
        }
    }

    public class IonSrcStateEventArgs : EventArgs
    {
        public IonSrcStateEventArgs(IonSrcState newState)
        {
            State = newState;
        }

        public IonSrcState State { get; set; }
    }

    /// <summary>
    /// Represents a generic IonSrc device.
    /// </summary>
    public interface IIonSrc
    {
        event EventHandler<IonSrcStateEventArgs> StateChange;

        /// <summary>
        /// Whether the connection port is open.
        /// </summary>
        bool IsIonSrcOpen { get; }

        void OpenIonSrc();

        void CloseIonSrc();

        void StartIonSrc();

        void StopIonSrc();

        void SetupIonSrc(double[] parameters);

        /// <summary>
        /// Sets the error handler.
        /// </summary>
        /// <param name="handler">The error handler.</param>
        void SetErrorHandler(Action<Enum, string> handler);

        void UpdateIonSrcParameters(double[] parameters);

        /// <summary>
        /// Gets the IonSrc config data.
        /// </summary>
        /// <param name="index">The IonSrc number.</param>
        /// <returns>The IonSrc config data.</returns>
        string GetIonSrcData(int index);

        double GetGas1Flow();

        double GetGas2Flow();
    }
}
