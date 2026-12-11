/** @type {import('next').NextConfig} */
const nextConfig = {
  // Minimal self-contained server for the Docker image
  output: "standalone",
  reactStrictMode: true,
  poweredByHeader: false,
};

export default nextConfig;
