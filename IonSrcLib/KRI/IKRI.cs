//#define RF
#define END_HALL

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IonSrcLib
{
    public interface IKRI : IIonSrc
    {
        void SetComPort(string state);
        string GetComPort();

        void Reset();

        void SelfTest();

        void SetOutput(string state);
        string GetOutput();

        void SetMode(string mode);
        string GetMode();

        string GetBeam();

        void SetActiveProgram(string program);
        string GetActiveProgram();

        void SetGas1Flow(string flow);
        string GetGas1FlowTarget();
        void SetGas2Flow(string flow);
        string GetGas2FlowTarget();
        void SetGas3Flow(string flow);
        string GetGas3FlowTarget();
        void SetGas4Flow(string flow);
        string GetGas4FlowTarget();

#if RF
        void SetBeamCurrent(string current);
        string GetBeamCurrentTarget();
        void SetBeamVoltage(string voltage);
        string GetBeamVoltageTarget();

        void SetAcceleratorCurrent(string current);
        string GetAcceleratorCurrentTarget();
        void SetAcceleratorVoltage(string voltage);
        string GetAcceleratorVoltageTarget();

        void SetRFPower(string power);
        string GetRFPowerTarget();

        void SetEmissionCurrent(string current);
        string GetEmissionCurrentTarget();
        void SetEmissionVoltage(string voltage);
        string GetEmissionVoltageTarget();

        void SetDischargeCurrent(string current);
        string GetDischargeCurrentTarget();
#endif

#if END_HALL
        void SetDischargeVoltage(string voltage);
        string GetDischargeVoltageTarget();
        void SetDischargeCurrent(string current);
        string GetDischargeCurrentTarget();

        void SetEmissionCurrent(string current);
        string GetEmissionCurrentTarget();
#endif
    }
}
