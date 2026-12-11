import type { Config } from "tailwindcss";

const config: Config = {
  content: ["./app/**/*.{ts,tsx}", "./components/**/*.{ts,tsx}", "./lib/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        ink: "#0A0B0E",
        surface: { DEFAULT: "#111318", raised: "#161920", hover: "#1A1E26" },
        line: { DEFAULT: "#1F232B", strong: "#2A2F3A" },
        fg: { DEFAULT: "#E6E8EC", muted: "#8A90A0", faint: "#5B6170" },
        brand: { DEFAULT: "#8B9DFF", soft: "rgba(139,157,255,0.12)" },
        up: { DEFAULT: "#3DD68C", soft: "rgba(61,214,140,0.12)" },
        down: { DEFAULT: "#F2555A", soft: "rgba(242,85,90,0.12)" },
        warn: { DEFAULT: "#F5A524", soft: "rgba(245,165,36,0.12)" },
      },
      fontFamily: {
        sans: ["var(--font-geist-sans)", "system-ui", "sans-serif"],
        mono: ["var(--font-geist-mono)", "ui-monospace", "monospace"],
      },
      keyframes: {
        ping: { "75%, 100%": { transform: "scale(2.4)", opacity: "0" } },
        shimmer: { "100%": { transform: "translateX(100%)" } },
        rise: { from: { opacity: "0", transform: "translateY(6px)" }, to: { opacity: "1", transform: "none" } },
      },
      animation: {
        ping: "ping 1.8s cubic-bezier(0,0,0.2,1) infinite",
        shimmer: "shimmer 1.6s infinite",
        rise: "rise .45s cubic-bezier(.2,.7,.2,1) both",
      },
    },
  },
  plugins: [],
};
export default config;
