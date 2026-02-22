using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XtalLib
{
    /// <summary>
    /// Error code for Xtal.
    /// </summary>
    public enum XtalErrorCode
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

    /// <summary>
    /// Xtal states.
    /// </summary>
    public enum XtalState
    {
        /// <summary>
        /// Close state.
        /// </summary>
        Close,

        /// <summary>
        /// Ready state.
        /// </summary>
        Ready,

        /// <summary>
        /// Idle state.
        /// </summary>
        Idle,

        /// <summary>
        /// Deposit state.
        /// </summary>
        Deposit
    }

    public static class XtalStateExtension
    {
        public static void Open(this XtalState state, XtalContext context)
        {
            if (state == XtalState.Close)
            {
                context.Open();
                context.ChangeState(XtalState.Ready);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Open(): invalid action.", CoaterLib.DeviceType.Xtal);
            }
        }

        public static void Close(this XtalState state, XtalContext context)
        {
            if (state == XtalState.Ready)
            {
                context.Close();
                context.ChangeState(XtalState.Close);
            }
            else
            {
                //CoaterLib.VCUtils.Log(state.ToString() + " -> Close(): invalid action.", CoaterLib.DeviceType.Xtal);
            }
        }

        public static void Start(this XtalState state, XtalContext context)
        {
            //context.RemoteStart();
            context.ChangeState(XtalState.Deposit);
            //if (state == XtalState.Ready || state == XtalState.Idle)
            //{
            //    context.RemoteStart();
            //    context.ChangeState(XtalState.Deposit);
            //}
            //else
            //{
            //    //CoaterLib.VCUtils.Log(state.ToString() + " -> Start(): invalid action.", CoaterLib.DeviceType.Xtal);
            //}
        }

        public static void ZeroThickness(this XtalState state, XtalContext context)
        {
            context.RemoteZeroThick();
            //if (state == XtalState.Ready || state == XtalState.Idle)
            //{
            //    context.RemoteZeroThick();
            //}
            //else
            //{
            //    //CoaterLib.VCUtils.Log(state.ToString() + " -> ZeroThickness(): invalid action.", CoaterLib.DeviceType.Xtal);
            //}
        }

        public static void Stop(this XtalState state, XtalContext context)
        {
            //context.RemoteStop();
            //System.Threading.Thread.Sleep(250);
            context.RemoteReset();
            context.ChangeState(XtalState.Ready);
            //if (state == XtalState.Idle || state == XtalState.Deposit)
            //{
            //    context.RemoteStop();
            //    System.Threading.Thread.Sleep(250);
            //    context.RemoteReset();
            //    context.ChangeState(XtalState.Ready);
            //}
            //else
            //{
            //    //CoaterLib.VCUtils.Log(state.ToString() + " -> Stop(): invalid action.", CoaterLib.DeviceType.Xtal);
            //}
        }

        public static void Setup(this XtalState state, XtalContext context, int film, double[] parameters)
        {
            context.UpdateXtalParameters(film, parameters);
            //if (state == XtalState.Ready || state == XtalState.Idle)
            //{
            //    context.UpdateXtalParameters(film, parameters);
            //}
            //else
            //{
            //    //CoaterLib.VCUtils.Log(state.ToString() + " -> Setup(int, double[]): invalid action.", CoaterLib.DeviceType.Xtal);
            //}
        }

        public static void InDeposit(this XtalState state, XtalContext context)
        {
            if (context.dCurrentThickness >= context.dFinalThickness)
            {
                context.ChangeState(XtalState.Idle);
            }
            //if (state == XtalState.Deposit)
            //{
            //    if (context.dCurrentThickness >= context.dFinalThickness)
            //    {
            //        context.ChangeState(XtalState.Idle);
            //    }
            //}
            //else
            //{
            //    //CoaterLib.VCUtils.Log(state.ToString() + " -> InDeposit(): invalid action.", CoaterLib.DeviceType.Xtal);
            //}
        }
    }

    /// <summary>
    /// Event data.
    /// </summary>
    public class XtalStateEventArgs : EventArgs
    {
        public XtalStateEventArgs(XtalState newState)
        {
            State = newState;
        }

        public XtalState State { get; set; }
    }

    /// <summary>
    /// Represents a generic Xtal device.
    /// </summary>
    public interface IXtal
    {
        event EventHandler<XtalStateEventArgs> StateChange;

        bool IsXtalOpen { get; }

        /// <summary>
        /// Opens a new Xtal connection.
        /// </summary>
        void OpenXtal();

        /// <summary>
        /// Closes the connection.
        /// </summary>
        void CloseXtal();

        /// <summary>
        /// Starts the active process.
        /// </summary>
        void StartXtal();

        /// <summary>
        /// Stops the process.
        /// </summary>
        void StopXtal();

        /// <summary>
        /// Setup parameters for the process.
        /// </summary>
        /// <param name="film">The film number.</param>
        /// <param name="parameters">Parameters for the specified <paramref name="film"/>.</param>
        void SetupXtal(int film, double[] parameters);

        /// <summary>
        /// Check for deposit status.
        /// </summary>
        void InDeposit();

        /// <summary>
        /// Sets the error handler.
        /// </summary>
        /// <param name="handler">The error handler.</param>
        void SetErrorHandler(Action<Enum, string> handler);

        /// <summary>
        /// Opens a new Xtal connection.
        /// </summary>
        void Open();

        /// <summary>
        /// Closes the connection.
        /// </summary>
        void Close();

        /// <summary>
        /// Starts the next layer of the active process.
        /// </summary>
        void RemoteStart();

        /// <summary>
        /// Stops the layer, puts power to zero, closes shutters, etc.
        /// </summary>
        void RemoteStop();

        /// <summary>
        /// If in Stop, resets to the Ready state, at the beginning of the process.
        /// </summary>
        void RemoteReset();

        /// <summary>
        /// Zeroes the thickness of the current layer.
        /// </summary>
        void RemoteZeroThick();

        /// <summary>
        /// Sounds an audible beep.
        /// </summary>
        void RemoteBeep();

        void UpdateXtalParameters(int film, double[] parameters);

        bool IsCrystalFail();

        /// <summary>
        /// Gets the current thickness.
        /// </summary>
        /// <returns>The current thickness.</returns>
        double GetThickness();

        /// <summary>
        /// Gets the current rate.
        /// </summary>
        /// <returns>The current rate.</returns>
        double GetRate();

        /// <summary>
        /// Gets the crystal life.
        /// </summary>
        /// <returns>The crystal life.</returns>
        double GetLife();

        /// <summary>
        /// Gets the raw frequency.
        /// </summary>
        /// <returns>The raw frequency.</returns>
        double GetFrequency();

        /// <summary>
        /// Gets End of process flag
        /// </summary>
        /// <returns>1 = true, 0 = false</returns>
        bool GetEndOfProcess();

        /// <summary>
        /// Updates the rise time 1.
        /// </summary>
        /// <param name="riseTime1"></param>
        void UpdateRiseTime1(int riseTime1);
        void UpdateSoakPower1(double soakPower1);
        void UpdateSoakTime1(int soakTime1);
        void UpdateRiseTime2(int riseTime2);
        void UpdateSoakPower2(double soakPower2);
        void UpdateSoakTime2(int soakTime2);
        void UpdateRateWatcherAccuracy(int accuracy);
        void UpdateRWHoldTime(int holdTime);
        void UpdateToolFactor2(double toolFactor2);
        void UpdateControlGain(double controlGain);
        void UpdateControlTimeConstant(double second);
        void UpdateControlDeadTime(double second);
        void UpdateMaxPower(double maxPower);
        void UpdateControlDelayTime(int time);

        /// <summary>
        /// Updates the final Thickness.
        /// </summary>
        /// <param name="thickness">The final thickness.</param>
        void UpdateFinalThickness(double thickness);

        /// <summary>
        /// Updates the deposite rate.
        /// </summary>
        /// <param name="rate">The deposite rate.</param>
        void UpdateDepositRate(double rate);

        /// <summary>
        /// Updates the tool factor.
        /// </summary>
        /// <param name="toolFactor">The tool factor.</param>
        void UpdateToolFactor(double toolFactor);

        /// <summary>
        /// Updates the density.
        /// </summary>
        /// <param name="density">The density.</param>
        void UpdateDensity(double density);

        /// <summary>
        /// Updates the Z-Ratio.
        /// </summary>
        /// <param name="zratio">The Z-Ratio.</param>
        void UpdateZRatio(double zratio);

        /// <summary>
        /// Updates all film parameters.
        /// </summary>
        /// <param name="xtalParams">All the film parameters.</param>
        void UpdateAllParams(double[] filmParams);

        /// <summary>
        /// Queries the final thickness.
        /// </summary>
        /// <returns>The final thickness.</returns>
        double QueryFinalThickness();

        /// <summary>
        /// Queries the tool factor.
        /// </summary>
        /// <returns>The tool factor.</returns>
        double QueryToolFactor();

        /// <summary>
        /// Queries the density.
        /// </summary>
        /// <returns>The density.</returns>
        double QueryDensity();

        /// <summary>
        /// Queries the Z-Ratio.
        /// </summary>
        /// <returns>The Z-Ratio.</returns>
        double QueryZRatio();
    }
}
