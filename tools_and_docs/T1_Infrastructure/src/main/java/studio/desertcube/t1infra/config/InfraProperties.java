package studio.desertcube.t1infra.config;

import org.springframework.boot.context.properties.ConfigurationProperties;

@ConfigurationProperties(prefix = "t1infra")
public class InfraProperties {
    /**
     * Frozen PT-02 pack hash. Client dataHash must match or lobby/queue returns 409.
     */
    private String expectedDataHash = "8b30ef9bea1dad5d1942ec8f708c3089e14e5de8605434d75ce9ec6fdfbeff9e";
    private String dbPath = "data/t1infra.sqlite3";

    public String getExpectedDataHash() {
        return expectedDataHash;
    }

    public void setExpectedDataHash(String expectedDataHash) {
        this.expectedDataHash = expectedDataHash;
    }

    public String getDbPath() {
        return dbPath;
    }

    public void setDbPath(String dbPath) {
        this.dbPath = dbPath;
    }
}
