module.exports = {
  apps: [
    {
      name: "Kawaii Frontend",
      script: "npm",
      args: "run start",
      instances: 1,
      exec_mode: "cluster",
      watch: false,
      env: {
        "NODE_ENV": "production",
      },
      listen_timeout: 60000,
      shutdown_with_message: true,
    },
  ]
}