using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IonSrcLib
{
    public abstract class IonSrcContext : IIonSrc
    {
        public event EventHandler<IonSrcStateEventArgs> StateChange;

        protected System.Diagnostics.Stopwatch IonSrcStopwatch;
        //protected System.Timers.Timer IonSrcTimer;
        //protected int iSyncPoint = -1;   // lock variable: 0 -> idle, 1 -> busy, -1 -> off
        protected long IonSrcTimerID;

        protected internal IonSrcState CurrentState;
        protected Action<Enum, string> ErrorHandler;
        protected IonSrcErrorCode ErrorCode = IonSrcErrorCode.None;
        protected string ErrorMessage = string.Empty;

        public double dGas1Flow { get; protected set; }
        public double dGas2Flow { get; protected set; }

        public abstract bool IsIonSrcOpen { get; }

        public abstract void OpenIonSrc();

        public abstract void CloseIonSrc();

        public abstract void StartIonSrc();

        public abstract void StopIonSrc();

        public abstract void SetupIonSrc(double[] parameters);

        public virtual void SetErrorHandler(Action<Enum, string> handler)
        {
            ErrorHandler = handler;
        }

        /// <summary>
        /// Gets the IonSrc config data.
        /// </summary>
        /// <param name="index">The IonSrc number.</param>
        /// <returns>The IonSrc config data.</returns>
        public abstract string GetIonSrcData(int index);

        public abstract double GetGas1Flow();

        public abstract double GetGas2Flow();

        /// <summary>
        /// Sets the command to be executed.
        /// </summary>
        /// <param name="command">The command name.</param>
        /// <param name="value">The value to be written (for write command).</param>
        /// <param name="priority">The priority for executing the command.</param>
        /// <returns>The positive ID number for this command, <b>-1</b> if an error has occurred.</returns>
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
        public abstract IonSrcErrorCode GetErrorCode();

        /// <summary>
        /// Gets the error message.
        /// </summary>
        /// <returns>The error message.</returns>
        public abstract string GetErrorMessage();

        public abstract void UpdateIonSrcParameters(double[] parameters);

        protected internal virtual void ChangeState(IonSrcState newState)
        {
            CurrentState = newState;
            OnStateChange(new IonSrcStateEventArgs(newState));
        }

        protected virtual void OnStateChange(IonSrcStateEventArgs e)
        {
            EventHandler<IonSrcStateEventArgs> handler = StateChange;

            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>
        /// Opens a new IonSrc connection.
        /// </summary>
        protected internal abstract void Open();

        /// <summary>
        /// Closes the connection.
        /// </summary>
        protected internal abstract void Close();

        /// <summary>
        /// Turns the beam on or off.
        /// </summary>
        /// <param name="onoff"><b>0</b> for off, <b>1</b> for on.</param>
        protected internal abstract void SetBeam(int onoff);
    }
}
