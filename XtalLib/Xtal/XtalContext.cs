using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XtalLib
{
    /// <summary>
    /// Base Class for Xtal devices.
    /// </summary>
    public abstract class XtalContext : IXtal
    {
        public event EventHandler<XtalStateEventArgs> StateChange;

        protected Action<Enum, string> ErrorHandler;

        protected System.Diagnostics.Stopwatch XtalStopwatch;
        protected long XtalTimerID;

        protected XtalState CurrentState;
        protected XtalErrorCode ErrorCode;
        protected string ErrorMessage;

        public bool CrystalFail { get; protected set; }
        public int iRiseTime1 { get; protected set; }
        public double dSoakPower1 { get; protected set; }
        public int iSoakTime1 { get; protected set; }
        public int iRiseTime2 { get; protected set; }
        public double dSoakPower2 { get; protected set; }
        public int iSoakTime2 { get; protected set; }
        public int iRateWatcherAccuracy { get; protected set; }
        public int iRWHoldTime { get; protected set; }
        public double dToolFactor2 { get; protected set; }
        public double dControlGain { get; protected set; }
        public double dControlTimeConstant { get; protected set; }
        public double dControlDeadTime { get; protected set; }
        public double dMaxPower { get; protected set; }
        public int iControlDelayTime { get; protected set; }
        public double dFinalThickness { get; protected set; }
        public double dDepositRate { get; protected set; }
        public double dToolFactor { get; protected set; }
        public double dDensity { get; protected set; }
        public double dZRatio { get; protected set; }
        public double dCurrentThickness { get; protected set; }
        public double dCurrentRate { get; protected set; }
        public double dCurrentLife { get; protected set; }
        public double dCurrentFrequency { get; protected set; }
        public bool bDepositState { get; protected set; }
        public bool bIdleState { get; protected set; }
        //public bool bIsEndOfProcess { get; protected set; }   

        public abstract bool IsXtalOpen { get; }

        public abstract void OpenXtal();

        public abstract void CloseXtal();

        public abstract void StartXtal();

        public abstract void ZeroThickness();

        public abstract void StopXtal();

        public abstract void SetupXtal(int film, double[] parameters);

        public abstract void InDeposit();

        public abstract bool IsCrystalFail();

        /// <summary>
        /// Gets the current thickness.
        /// </summary>
        /// <returns>The current thickness.</returns>
        public abstract double GetThickness();

        /// <summary>
        /// Gets the current rate.
        /// </summary>
        /// <returns>The current rate.</returns>
        public abstract double GetRate();

        /// <summary>
        /// Gets the crystal life.
        /// </summary>
        /// <returns>The crystal life.</returns>
        public abstract double GetLife();

        /// <summary>
        /// Gets the raw frequency.
        /// </summary>
        /// <returns>The raw frequency.</returns>
        public abstract double GetFrequency();

        /// <summary>
        /// Gets End of process flag
        /// </summary>
        /// <returns>1 = true, 0 = false</returns>
        public abstract bool GetEndOfProcess();

        /// <summary>
        /// Updates the rise time 1.
        /// </summary>
        /// <param name="riseTime1"></param>
        public abstract void UpdateRiseTime1(int riseTime1);

        public abstract void UpdateSoakPower1(double soakPower1);
        public abstract void UpdateSoakTime1(int soakTime1);
        public abstract void UpdateRiseTime2(int riseTime2);
        public abstract void UpdateSoakPower2(double soakPower2);
        public abstract void UpdateSoakTime2(int soakTime2);
        public abstract void UpdateRateWatcherAccuracy(int accuracy);
        public abstract void UpdateRWHoldTime(int holdTime);
        public abstract void UpdateToolFactor2(double toolFactor2);
        public abstract void UpdateControlGain(double controlGain);
        public abstract void UpdateControlTimeConstant(double second);
        public abstract void UpdateControlDeadTime(double second);
        public abstract void UpdateMaxPower(double maxPower);
        public abstract void UpdateControlDelayTime(int time);

        /// <summary>
        /// Updates the final Thickness.
        /// </summary>
        /// <param name="thickness">The final thickness.</param>
        public abstract void UpdateFinalThickness(double thickness);

        /// <summary>
        /// Updates the deposite rate.
        /// </summary>
        /// <param name="rate">The deposite rate.</param>
        public abstract void UpdateDepositRate(double rate);

        /// <summary>
        /// Updates the tool factor.
        /// </summary>
        /// <param name="toolFactor">The tool factor.</param>
        public abstract void UpdateToolFactor(double toolFactor);

        /// <summary>
        /// Updates the density.
        /// </summary>
        /// <param name="density">The density.</param>
        public abstract void UpdateDensity(double density);

        /// <summary>
        /// Updates the Z-Ratio.
        /// </summary>
        /// <param name="zratio">The Z-Ratio.</param>
        public abstract void UpdateZRatio(double zratio);

        /// <summary>
        /// Updates all film parameters.
        /// </summary>
        /// <param name="xtalParams">All the film parameters.</param>
        public abstract void UpdateAllParams(double[] filmParams);

        /// <summary>
        /// Queries the final thickness.
        /// </summary>
        /// <returns>The final thickness.</returns>
        public abstract double QueryFinalThickness();

        /// <summary>
        /// Queries the tool factor.
        /// </summary>
        /// <returns>The tool factor.</returns>
        public abstract double QueryToolFactor();

        /// <summary>
        /// Queries the density.
        /// </summary>
        /// <returns>The density.</returns>
        public abstract double QueryDensity();

        /// <summary>
        /// Queries the Z-Ratio.
        /// </summary>
        /// <returns>The Z-Ratio.</returns>
        public abstract double QueryZRatio();

        /// <summary>
        /// Sets the command to be executed.
        /// </summary>
        /// <param name="command">The command name.</param>
        /// <param name="value">The value to be written (for write command).</param>
        /// <param name="priority">The priority for executing the command.</param>
        /// <returns>The positive ID number for this command; <b>-1</b> if an error has occurred.</returns>
        public abstract long SetCommand(string command, string value, int priority);

        /// <summary>
        /// Gets the Response message associated with the command id.
        /// </summary>
        /// <param name="id">The command id returned by SetCommand().</param>
        /// <returns>The response message; <b>null</b> if an error has occurred.</returns>
        public abstract string GetResponse(long id);

        /// <summary>
        /// Gets the status message.
        /// </summary>
        /// <returns>The status message, or an empty string if no information is available.</returns>
        public abstract string GetAllStatus();

        /// <summary>
        /// Gets the error code.
        /// </summary>
        /// <returns>The error code.</returns>
        public abstract XtalErrorCode GetErrorCode();

        /// <summary>
        /// Gets the error message.
        /// </summary>
        /// <returns>The error message.</returns>
        public abstract string GetErrorMessage();

        /// <summary>
        /// Sets the error handler.
        /// </summary>
        /// <param name="handler">The error handler.</param>
        public virtual void SetErrorHandler(Action<Enum, string> handler)
        {
            ErrorHandler = handler;
        }

        /// <summary>
        /// Opens a new Xtal connection.
        /// </summary>
        public abstract void Open();

        /// <summary>
        /// Closes the connection.
        /// </summary>
        public abstract void Close();

        /// <summary>
        /// Starts the next layer of the active process.
        /// </summary>
        public abstract void RemoteStart();

        /// <summary>
        /// Stops the layer, puts power to zero, closes shutters, etc.
        /// </summary>
        public abstract void RemoteStop();

        /// <summary>
        /// If in Stop, resets to the Ready state, at the beginning of the process.
        /// </summary>
        public abstract void RemoteReset();

        /// <summary>
        /// Zeroes the thickness of the current layer.
        /// </summary>
        public abstract void RemoteZeroThick();

        /// <summary>
        /// Sounds an audible beep.
        /// </summary>
        public abstract void RemoteBeep();

        public abstract void UpdateXtalParameters(int film, double[] parameters);

        protected internal virtual void ChangeState(XtalState newState)
        {
            CurrentState = newState;
            OnStateChange(new XtalStateEventArgs(newState));
        }

        protected virtual void OnStateChange(XtalStateEventArgs e)
        {
            EventHandler<XtalStateEventArgs> handler = StateChange;

            if (handler != null)
            {
                handler(this, e);
            }
        }
    }
}
