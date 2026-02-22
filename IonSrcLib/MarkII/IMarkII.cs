using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace IonSrcLib
{
    /// <summary>
    /// Represents a MarkII device.
    /// </summary>
    public interface IMarkII : IIonSrc
    {
        /// <summary>
        /// Sets the control mode.
        /// </summary>
        /// <param name="mode"><b>0</b> for manual, <b>1</b> for auto.</param>
        void SetControlMode(int mode);

        /// <summary>
        /// Sets source gas channel 1 as the master gas channel.
        /// </summary>
        void SetGas1Master();

        /// <summary>
        /// Sets source gas channel 1 start flow when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="flow">The start flow.</param>
        void SetGas1StartFlow(double flow);

        /// <summary>
        /// Sets source gas channel 1 flow as a proportion of the master gas channel flow
        /// when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="ratio">The proportion in percentage.</param>
        void SetGas1Proportion(int ratio);

        /// <summary>
        /// Sets source gas channel 2 as the master gas channel.
        /// </summary>
        void SetGas2Master();

        /// <summary>
        /// Sets source gas channel 2 start flow when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="flow">The start flow.</param>
        void SetGas2StartFlow(double flow);

        /// <summary>
        /// Sets source gas channel 2 flow as a proportion of the master gas channel flow
        /// when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="ratio">The proportion in percentage.</param>
        void SetGas2Proportion(int ratio);

        /// <summary>
        /// Sets the target voltage for the anode.
        /// </summary>
        /// <param name="voltage">The anode voltage.</param>
        void SetAnodeVoltage(int voltage);

        /// <summary>
        /// Sets the anode current when the controller's AI SETPOINT feature is active in the AUTO mode.
        /// </summary>
        /// <param name="current">The anode current.</param>
        void SetAnodeCurrent(double current);

        /// <summary>
        /// Sets the maximum AC current that the cathode module can supply to the filament.
        /// </summary>
        /// <param name="current">The cathode current limit.</param>
        void SetCathodeCurrentLimit(double current);

        /// <summary>
        /// Sets the emission current when the controller's EI SETPOINT feature is active in the AUTO mode.
        /// </summary>
        /// <param name="current">The emission current.</param>
        void SetEmissionCurrent(double current);

        /// <summary>
        /// Sets the neutralizer current when the controller's NI SETPOINT feature is active in the AUTO mode.
        /// </summary>
        /// <param name="current">The neutralizer current.</param>
        void SetNeutralizerCurrent(double current);

        /// <summary>
        /// Gets the source gas channel 1 flow limit.
        /// </summary>
        /// <returns>The flow limit.</returns>
        int GetGas1FlowLimit();

        /// <summary>
        /// Gets the source gas channel 1 start flow.
        /// </summary>
        /// <returns>The start flow.</returns>
        double GetGas1StartFlow();

        /// <summary>
        /// Gets the source gas channel 1 run ratio.
        /// </summary>
        /// <returns>The run ratio.</returns>
        int GetGas1RunRatio();

        /// <summary>
        /// Gets the source gas channel 2 flow limit.
        /// </summary>
        /// <returns>The flow limit.</returns>
        int GetGas2FlowLimit();

        /// <summary>
        /// Gets the source gas channel 2 start flow.
        /// </summary>
        /// <returns>The start flow.</returns>
        double GetGas2StartFlow();

        /// <summary>
        /// Gets the source gas channel 2 run ratio.
        /// </summary>
        /// <returns>The run ratio.</returns>
        int GetGas2RunRatio();

        /// <summary>
        /// Gets the anode voltage target.
        /// </summary>
        /// <returns>The anode voltage target.</returns>
        int GetAnodeVoltageTarget();

        /// <summary>
        /// Gets the anode current target.
        /// </summary>
        /// <returns>The anode current target.</returns>
        double GetAnodeCurrentTarget();

        /// <summary>
        /// Gets the cathode current limit.
        /// </summary>
        /// <returns>The cathode current limit.</returns>
        double GetCathodeCurrentLimit();

        /// <summary>
        /// Gets the emission current target.
        /// </summary>
        /// <returns>The emission current target.</returns>
        double GetEmissionCurrentTarget();

        /// <summary>
        /// Gets the neutralizer current target.
        /// </summary>
        /// <returns>The neutralizer current target.</returns>
        int GetNeutralizerCurrentTarget();
    }
}
