using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CoaterLib
{
    /// <summary>
    /// Device types.
    /// </summary>
    public enum DeviceType
    {
        /// <summary>
        /// Unknown device.
        /// </summary>
        Unknown,

        /// <summary>
        /// Vacuum Coater.
        /// </summary>
        VACCoater,

        /// <summary>
        /// PLC device.
        /// </summary>
        PLC,

        /// <summary>
        /// Xtal device.
        /// </summary>
        Xtal,

        /// <summary>
        /// IonSrc device.
        /// </summary>
        IonSrc,

        /// <summary>
        /// Auto Coater.
        /// </summary>
        AutoCoater,

        /// <summary>
        /// Data.
        /// </summary>
        Data
    }

    /// <summary>
    /// Editor actions.
    /// </summary>
    public enum EditorAction
    {
        /// <summary>
        /// Action finished.
        /// </summary>
        Finished,
        
        /// <summary>
        /// Insert action.
        /// </summary>
        Insert,
        
        /// <summary>
        /// Delete action.
        /// </summary>
        Delete,
        
        /// <summary>
        /// Move up action.
        /// </summary>
        MoveUp,
        
        /// <summary>
        /// Move down action
        /// </summary>
        MoveDown,
        
        /// <summary>
        /// Previous page action.
        /// </summary>
        PrevPage,
        
        /// <summary>
        /// Next page action.
        /// </summary>
        NextPage
    }

    public enum AlarmLevel
    {
        None, Warn, Error, Fail
    }

    /// <summary>
    /// Common utilities.
    /// </summary>
    public interface IVCUtils
    {
        // dummy interface
    }
}
