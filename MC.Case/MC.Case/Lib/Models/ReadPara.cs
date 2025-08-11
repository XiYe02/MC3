using MC.Case.Lib.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Case.Lib.Models
{
    /// <summary>
    /// 随机读/多块读参数model
    /// </summary>
    public class ReadPara
    {
        /// <summary>
        /// 首地址
        /// </summary>
        public int Addr { get; set; }

        /// <summary>
        /// 存储区
        /// </summary>
        public Areas Area { get; set; }

        /// <summary>
        /// 读个数(多块读需要)
        /// </summary>
        public short Count { get; set; } = 1;

        /// <summary>
        /// 返回的数据
        /// </summary>
        public byte[] DataBytes { get; set; }
    }
}
