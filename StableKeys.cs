using ProcessMemoryDataFinder.Structured;
[MemoryAddress("[[[[CurrentRuleset]+0xAC]+0x10]+0x4]")]
public class StableKeys {
 [MemoryAddress("+0x4")]public int Size {get;set;}
 [MemoryAddress("[+0x8]+0x14")]public int K1Count {get;set;}
 [MemoryAddress("[+0xC]+0x14")]public int K2Count {get;set;}
 [MemoryAddress("[+0x10]+0x14")]public int M1Count {get;set;}
 [MemoryAddress("[+0x14]+0x14")]public int M2Count {get;set;}
 [MemoryAddress("[+0x8]+0x1C")]public bool K1Pressed {get;set;}
 [MemoryAddress("[+0xC]+0x1C")]public bool K2Pressed {get;set;}
 [MemoryAddress("[+0x10]+0x1C")]public bool M1Pressed {get;set;}
 [MemoryAddress("[+0x14]+0x1C")]public bool M2Pressed {get;set;}
}
[MemoryAddress("[[[8D7DD0B90800000033C0F3AB8BCE894DDCB9+0x2A]]+0x8]")]
public class LiveBindings {
 [MemoryAddress("+0x4")] public int Size{get;set;}
 [MemoryAddress("+0x8")] public int A{get;set;}
 [MemoryAddress("+0x18")] public int B{get;set;}
 [MemoryAddress("+0x14")] public int Left{get;set;}
 [MemoryAddress("+0x24")] public int Right{get;set;}
}

