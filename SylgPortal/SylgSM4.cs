using System;
using System.Text;

namespace SylgPortal;

public static class SylgSM4
{
	private static readonly byte[] SBOX = new byte[256]
	{
		214, 144, 233, 254, 204, 225, 61, 183, 22, 182,
		20, 194, 40, 251, 44, 5, 43, 103, 154, 118,
		42, 190, 4, 195, 170, 68, 19, 38, 73, 134,
		6, 153, 156, 66, 80, 244, 145, 239, 152, 122,
		51, 84, 11, 67, 237, 207, 172, 98, 228, 179,
		28, 169, 201, 8, 232, 149, 128, 223, 148, 250,
		117, 143, 63, 166, 71, 7, 167, 252, 243, 115,
		23, 186, 131, 89, 60, 25, 230, 133, 79, 168,
		104, 107, 129, 178, 113, 100, 218, 139, 248, 235,
		15, 75, 112, 86, 157, 53, 30, 36, 14, 94,
		99, 88, 209, 162, 37, 34, 124, 59, 1, 33,
		120, 135, 212, 0, 70, 87, 159, 211, 39, 82,
		76, 54, 2, 231, 160, 196, 200, 158, 234, 191,
		138, 210, 64, 199, 56, 181, 163, 247, 242, 206,
		249, 97, 21, 161, 224, 174, 93, 164, 155, 52,
		26, 85, 173, 147, 50, 48, 245, 140, 177, 227,
		29, 246, 226, 46, 130, 102, 202, 96, 192, 41,
		35, 171, 13, 83, 78, 111, 213, 219, 55, 69,
		222, 253, 142, 47, 3, 255, 106, 114, 109, 108,
		91, 81, 141, 27, 175, 146, 187, 221, 188, 127,
		17, 217, 92, 65, 31, 16, 90, 216, 10, 193,
		49, 136, 165, 205, 123, 189, 45, 116, 208, 18,
		184, 229, 180, 176, 137, 105, 151, 74, 12, 150,
		119, 126, 101, 185, 241, 9, 197, 110, 198, 132,
		24, 240, 125, 236, 58, 220, 77, 32, 121, 238,
		95, 62, 215, 203, 57, 72
	};

	private static readonly uint[] FK = new uint[4] { 2746333894u, 1453994832u, 1736282519u, 2993693404u };

	private static readonly uint[] CK = new uint[32]
	{
		462357u, 472066609u, 943670861u, 1415275113u, 1886879365u, 2358483617u, 2830087869u, 3301692121u, 3773296373u, 4228057617u,
		404694573u, 876298825u, 1347903077u, 1819507329u, 2291111581u, 2762715833u, 3234320085u, 3705924337u, 4177462797u, 337322537u,
		808926789u, 1280531041u, 1752135293u, 2223739545u, 2695343797u, 3166948049u, 3638552301u, 4110090761u, 269950501u, 741554753u,
		1213159005u, 1684763257u
	};

	private static uint Rotl(uint x, int n)
	{
		uint num = x << n;
		uint num2 = (uint)((int)x >> 32 - n);
		return num | num2;
	}

	private static uint GetUIntBE(byte[] b, int i)
	{
		return (uint)((b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3]);
	}

	private static void PutUIntBE(byte[] b, int i, uint v)
	{
		b[i] = (byte)(v >> 24);
		b[i + 1] = (byte)(v >> 16);
		b[i + 2] = (byte)(v >> 8);
		b[i + 3] = (byte)v;
	}

	private static uint Tau(uint a)
	{
		byte[] array = new byte[4];
		PutUIntBE(array, 0, a);
		return (uint)((SBOX[array[0]] << 24) | (SBOX[array[1]] << 16) | (SBOX[array[2]] << 8) | SBOX[array[3]]);
	}

	private static uint L(uint b)
	{
		return b ^ Rotl(b, 2) ^ Rotl(b, 10) ^ Rotl(b, 18) ^ Rotl(b, 24);
	}

	private static uint L2(uint b)
	{
		return b ^ Rotl(b, 13) ^ Rotl(b, 23);
	}

	private static uint T(uint x)
	{
		return L(Tau(x));
	}

	private static uint T2(uint x)
	{
		return L2(Tau(x));
	}

	private static uint[] KeySchedule(byte[] key)
	{
		uint[] array = new uint[36];
		for (int i = 0; i < 4; i++)
		{
			array[i] = GetUIntBE(key, i * 4) ^ FK[i];
		}
		uint[] array2 = new uint[32];
		for (int i = 0; i < 32; i++)
		{
			array[i + 4] = array[i] ^ T2(array[i + 1] ^ array[i + 2] ^ array[i + 3] ^ CK[i]);
			array2[i] = array[i + 4];
		}
		return array2;
	}

	private static void CryptBlock(uint[] rk, byte[] input, int inOff, byte[] output, int outOff)
	{
		uint[] array = new uint[36];
		for (int i = 0; i < 4; i++)
		{
			array[i] = GetUIntBE(input, inOff + i * 4);
		}
		for (int i = 0; i < 32; i++)
		{
			array[i + 4] = array[i] ^ T(array[i + 1] ^ array[i + 2] ^ array[i + 3] ^ rk[i]);
		}
		PutUIntBE(output, outOff, array[35]);
		PutUIntBE(output, outOff + 4, array[34]);
		PutUIntBE(output, outOff + 8, array[33]);
		PutUIntBE(output, outOff + 12, array[32]);
	}

	public static string EncryptCBC(string secretKey, string iv, string plaintext)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(secretKey);
		byte[] bytes2 = Encoding.UTF8.GetBytes(iv);
		byte[] bytes3 = Encoding.UTF8.GetBytes(plaintext);
		int num = 16 - bytes3.Length % 16;
		byte[] array = new byte[bytes3.Length + num];
		Array.Copy(bytes3, array, bytes3.Length);
		for (int i = bytes3.Length; i < array.Length; i++)
		{
			array[i] = (byte)num;
		}
		uint[] rk = KeySchedule(bytes);
		byte[] array2 = new byte[array.Length];
		byte[] array3 = bytes2;
		for (int j = 0; j < array.Length; j += 16)
		{
			byte[] array4 = new byte[16];
			for (int i = 0; i < 16; i++)
			{
				array4[i] = (byte)(array[j + i] ^ array3[i]);
			}
			CryptBlock(rk, array4, 0, array2, j);
			array3 = new byte[16];
			Array.Copy(array2, j, array3, 0, 16);
		}
		return Convert.ToBase64String(array2);
	}
}
